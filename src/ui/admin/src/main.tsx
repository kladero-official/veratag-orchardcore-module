import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'
import { loadVeratagAdminConfig } from './app/config/loadVeratagAdminConfig'
import { ErrorPage } from './app/ui-components/shared/error-page/ErrorPage'

const rootElement = document.getElementById('veratag-admin-root')

if (rootElement === null) throw new Error('Missing admin root.')
const root = createRoot(rootElement)
try {
  const config = loadVeratagAdminConfig()
  document.title = `vera[tag] ${config.cmsDisplayName} | Kladero`
  root.render(
    <StrictMode>
      <App />
    </StrictMode>,
  )
} catch (error) {
  root.render(
    <div className="veratag-admin-app">
      <ErrorPage
        code="500"
        title="Invalid admin configuration"
        message={error instanceof Error ? error.message : 'Invalid admin configuration.'}
      />
    </div>,
  )
}
