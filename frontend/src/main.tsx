import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './app/App';
import { AppProviders } from './app/providers/AppProviders';
import './styles/tokens.css';
import './styles/global.css';
import './styles/layout.css';

const rootElement = document.getElementById('root');
if (!rootElement) throw new Error('Nie znaleziono elementu root.');

createRoot(rootElement).render(<StrictMode><AppProviders><App /></AppProviders></StrictMode>);
