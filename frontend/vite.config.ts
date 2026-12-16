import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

function requiredPort(value: string | undefined, name: string): number {
  const port = Number(value);
  if (!Number.isInteger(port) || port < 1 || port > 65535) {
    throw new Error(`${name} musi być portem od 1 do 65535.`);
  }
  return port;
}

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const target = env.API_PROXY_TARGET;
  if (!target || !/^https?:\/\/[^\s]+$/i.test(target)) {
    throw new Error('API_PROXY_TARGET musi być poprawnym adresem HTTP(S).');
  }

  return {
    plugins: [react()],
    server: {
      host: env.DEV_HOST || '127.0.0.1',
      port: requiredPort(env.DEV_PORT || '5173', 'DEV_PORT'),
      strictPort: true,
      proxy: { '/api': { target, changeOrigin: true } },
    },
  };
});
