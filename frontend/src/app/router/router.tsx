import { Navigate, Route, Routes } from 'react-router-dom';
import { HomePage } from '../pages/HomePage';
import { RequireAuth } from './RequireAuth';
import { PublicOnlyRoute } from './PublicOnlyRoute';
import { LoginPage } from '../../features/auth/pages/LoginPage';
import { RegisterPage } from '../../features/auth/pages/RegisterPage';

export function AppRouter() {
  return <Routes>
    <Route element={<PublicOnlyRoute />}><Route path="/login" element={<LoginPage />} /><Route path="/register" element={<RegisterPage />} /></Route>
    <Route element={<RequireAuth />}><Route path="/" element={<HomePage />} /></Route>
    <Route path="*" element={<Navigate to="/" replace />} />
  </Routes>;
}
