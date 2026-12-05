import { readdirSync, readFileSync, writeFileSync, mkdirSync, lstatSync } from 'node:fs';
import path from 'node:path';
import { deflateRawSync, inflateRawSync } from 'node:zlib';
/** The module targets embed absolute source paths in the assembly, so every release compiles in a folder of this name under the temporary directory. */
export const BUILD_FOLDER = 'veratag-orchardcore-build';
export function files(root) {
  return readdirSync(root).sort().flatMap(name => {
    const file = path.join(root, name), stat = lstatSync(file);
    if (stat.isSymbolicLink()) throw new Error(`Symlink prohibited: ${file}`);
    if (stat.isDirectory()) return files(file).map(item => `${name}/${item}`);
    if (!stat.isFile()) throw new Error(`Not a regular file: ${file}`);
    return [name];
  });
}
function safe(name) {
  if (!name || name.includes('\\') || name.includes(':') || name.split('/').some(part => !part || part === '.' || part === '..')) throw new Error(`Unsafe ZIP path: ${name}`);
}
export function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) { crc ^= byte; for (let i=0;i<8;i++) crc = (crc >>> 1) ^ ((crc & 1) ? 0xedb88320 : 0); }
  return (crc ^ 0xffffffff) >>> 0;
}
export function zip(entries) {
  const local=[], central=[]; let offset=0;
  for (const name of [...entries.keys()].sort()) {
    safe(name); const bytes=entries.get(name), n=Buffer.from(name), packed=deflateRawSync(bytes,{level:9}), crc=crc32(bytes);
    const a=Buffer.alloc(30), b=Buffer.alloc(46);
    a.writeUInt32LE(0x04034b50); a.writeUInt16LE(20,4); a.writeUInt16LE(0x800,6); a.writeUInt16LE(8,8); a.writeUInt16LE(0x5021,12); a.writeUInt32LE(crc,14); a.writeUInt32LE(packed.length,18); a.writeUInt32LE(bytes.length,22); a.writeUInt16LE(n.length,26);
    b.writeUInt32LE(0x02014b50); b.writeUInt16LE(20,4); b.writeUInt16LE(20,6); b.writeUInt16LE(0x800,8); b.writeUInt16LE(8,10); b.writeUInt16LE(0x5021,14); b.writeUInt32LE(crc,16); b.writeUInt32LE(packed.length,20); b.writeUInt32LE(bytes.length,24); b.writeUInt16LE(n.length,28); b.writeUInt32LE(offset,42);
    local.push(a,n,packed); central.push(b,n); offset+=a.length+n.length+packed.length;
  }
  const directory=Buffer.concat(central), end=Buffer.alloc(22); end.writeUInt32LE(0x06054b50); end.writeUInt16LE(entries.size,8); end.writeUInt16LE(entries.size,10); end.writeUInt32LE(directory.length,12); end.writeUInt32LE(offset,16);
  return Buffer.concat([...local,directory,end]);
}
export function unzip(bytes) {
  let end=bytes.length-22;
  while (end>=Math.max(0,bytes.length-65557) && bytes.readUInt32LE(end)!==0x06054b50) end--;
  if(end<0 || bytes.readUInt32LE(end)!==0x06054b50) throw new Error('ZIP directory missing');
  let cursor=bytes.readUInt32LE(end+16); const count=bytes.readUInt16LE(end+10), result=new Map();
  for(let i=0;i<count;i++) {
    if(bytes.readUInt32LE(cursor)!==0x02014b50) throw new Error('Invalid ZIP central entry');
    const method=bytes.readUInt16LE(cursor+10), crc=bytes.readUInt32LE(cursor+16), size=bytes.readUInt32LE(cursor+20), length=bytes.readUInt32LE(cursor+24), n=bytes.readUInt16LE(cursor+28), extra=bytes.readUInt16LE(cursor+30), comment=bytes.readUInt16LE(cursor+32), local=bytes.readUInt32LE(cursor+42), name=bytes.subarray(cursor+46,cursor+46+n).toString('utf8');
    cursor+=46+n+extra+comment; if(name.endsWith('/')) continue; safe(name);
    if(result.has(name) || bytes.readUInt32LE(local)!==0x04034b50) throw new Error(`Invalid ZIP entry: ${name}`);
    const start=local+30+bytes.readUInt16LE(local+26)+bytes.readUInt16LE(local+28), payload=bytes.subarray(start,start+size);
    const data=method===0?payload:method===8?inflateRawSync(payload):null;
    if(!data || data.length!==length || crc32(data)!==crc) throw new Error(`ZIP integrity failure: ${name}`);
    result.set(name,data);
  }
  return result;
}
export function canonicalPackage(file) { const entries=unzip(readFileSync(file)); if(entries.has('.signature.p7s')) throw new Error('Package must be unsigned'); writeFileSync(file,zip(entries)); }
/** The package travels on its own, so it must carry the same licensing documents as the release around it. */
export function assertPackagedDocuments(file, root) { const entries=unzip(readFileSync(file)); for(const name of ['LICENSE','THIRD_PARTY_NOTICES.txt','TRADEMARKS.md']) if(!entries.get(name)?.equals(readFileSync(path.join(root,name)))) throw new Error(`NuGet package lacks the current ${name}`); }
export function folderEntries(root) {return new Map(files(root).map(name=>[name,readFileSync(path.join(root,name))]));}
export function writeZip(file, entries) {mkdirSync(path.dirname(file),{recursive:true}); writeFileSync(file,zip(entries)); console.log(`wrote ${file}`);}
