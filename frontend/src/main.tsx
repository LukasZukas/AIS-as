import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
// Self-hosted variable font (files are bundled by Vite, no request to Google Fonts).
import '@fontsource-variable/manrope'
import './styles/global.css'
import App from './App'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
