import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from '@/context/AuthContext';
import { ProtectedRoute } from '@/components/auth/ProtectedRoute';
import { AppLayout } from '@/components/layout/AppLayout';
import { LoginPage } from '@/pages/LoginPage';
import { DashboardPage } from '@/pages/DashboardPage';
import { CreateContractPage } from '@/pages/CreateContractPage';
import { UsersAdminPage } from '@/pages/UsersAdminPage';

export const App: React.FC = () => {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/login" element={<LoginPage />} />

          <Route
            path="/"
            element={
              <ProtectedRoute>
                <AppLayout />
              </ProtectedRoute>
            }
          >
            <Route index element={<DashboardPage />} />
            <Route
              path="contracts/new"
              element={
                <ProtectedRoute allowedRoles={['Sales', 'Admin']}>
                  <CreateContractPage />
                </ProtectedRoute>
              }
            />
            <Route path="contracts" element={<DashboardPage />} />
            <Route
              path="admin/users"
              element={
                <ProtectedRoute allowedRoles={['Admin']}>
                  <UsersAdminPage />
                </ProtectedRoute>
              }
            />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
};

export default App;
