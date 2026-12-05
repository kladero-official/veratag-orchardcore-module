import path from 'node:path';
import { mkdirSync, rmSync, readFileSync } from 'node:fs';
import { run } from './process.mjs';
import { BUILD_FOLDER } from './package-module.mjs';
const root=process.cwd(), dist=path.resolve('dist'), p=JSON.parse(readFileSync('package.json','utf8'));
if(p.name!=='veratag-orchardcore-module'||!/^\d+\.\d+\.\d+$/.test(p.version))throw new Error('Invalid release identity');
mkdirSync(dist,{recursive:true});rmSync(path.join(dist,`${p.name}-${p.version}.zip`),{force:true});const env={...process.env,MSYS_NO_PATHCONV:'1',MSYS2_ARG_CONV_EXCL:'*'};
run('docker',['build','-f',path.join(root,'scripts/Dockerfile'),'-t','veratag-orchardcore-release',path.join(root,'scripts')],{env});
run('docker',['run','--rm','--mount',`type=bind,source=${root},target=/source,readonly`,'--mount',`type=bind,source=${dist},target=/out`,'veratag-orchardcore-release','sh','-ec',`mkdir /tmp/${BUILD_FOLDER}; cd /tmp/${BUILD_FOLDER}; tar --exclude=./node_modules --exclude=./dist --exclude=./.git --exclude="*/obj" --exclude="*/bin" -C /source -cf - . | tar -xf -; npm ci; node scripts/build-zip-release.mjs; cp dist/*.zip /out/`],{env});
