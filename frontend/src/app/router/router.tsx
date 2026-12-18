import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { ActivityDetailsPage } from '../../features/activities/pages/ActivityDetailsPage';
import { TrainingLayout } from '../../features/activities/pages/TrainingLayout';
import { LoginPage } from '../../features/auth/pages/LoginPage';
import { RegisterPage } from '../../features/auth/pages/RegisterPage';
import { GarminSetupPage } from '../../features/garmin';
import { StatisticsPage } from '../../features/statistics/StatisticsPage';
import { AppLayout } from '../layouts/AppLayout';
import { AuthLayout } from '../layouts/AuthLayout';
import { ProfilePage } from '../pages/ProfilePage';
import { PublicOnlyRoute } from './PublicOnlyRoute';
import { RequireAuth } from './RequireAuth';
import { RequireGarminConnection } from './RequireGarminConnection';

export function AppRouter() {
  return (
    <Routes>
      <Route element={<PublicOnlyRoute />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route element={<RequireGarminConnection setup />}>
          <Route
            path="/garmin/setup"
            element={<AuthLayout><GarminSetupPage /></AuthLayout>}
          />
        </Route>
        <Route element={<RequireGarminConnection />}>
          <Route element={<AppLayout />}>
            <Route index element={<Navigate to="/timeline" replace />} />
            <Route element={<TrainingLayout />}>
              <Route path="/timeline" element={null} />
              <Route path="/activities/:activityId" element={<ActivityDetailsPage />} />
            </Route>
            <Route path="/statistics" element={<StatisticsPage />} />
            <Route path="/profile" element={<ProfilePage />} />
          </Route>
        </Route>
      </Route>
      <Route
        path="*"
        element={
          <AuthLayout>
            <h1>Nie znaleziono strony</h1>
            <Link to="/">Wróć do aplikacji</Link>
          </AuthLayout>
        }
      />
    </Routes>
  );
}
