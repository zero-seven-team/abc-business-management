import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from '@/context/AuthContext';
import { ProtectedRoute } from '@/components/auth/ProtectedRoute';
import { AppLayout } from '@/components/layout/AppLayout';
import { LoginPage } from '@/pages/LoginPage';
import { DashboardPage } from '@/pages/DashboardPage';
import { ContractsListPage } from '@/pages/ContractsListPage';
import { CreateContractPage } from '@/pages/CreateContractPage';
import { ContractDetailPage } from '@/pages/ContractDetailPage';
import { EditContractPage } from '@/pages/EditContractPage';
import { CustomersPage } from '@/pages/CustomersPage';
import { CustomerDetailPage } from '@/pages/CustomerDetailPage';
import { AuditLogsPage } from '@/pages/AuditLogsPage';
import { UsersAdminPage } from '@/pages/UsersAdminPage';
import { WorkflowsAdminPage } from '@/pages/WorkflowsAdminPage';
import { ApprovalsInboxPage } from '@/pages/ApprovalsInboxPage';
import { NotificationsPage } from '@/pages/NotificationsPage';
import { OutboxAdminPage } from '@/pages/OutboxAdminPage';
import { PriceListsPage } from '@/pages/PriceListsPage';
import { PriceListFormPage } from '@/pages/PriceListFormPage';
import { PriceListDetailPage } from '@/pages/PriceListDetailPage';
import { ActualVolumesPage } from '@/pages/ActualVolumesPage';
import { ActualVolumeFormPage } from '@/pages/ActualVolumeFormPage';
import { ActualVolumeDetailPage } from '@/pages/ActualVolumeDetailPage';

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

            <Route path="contracts" element={<ContractsListPage />} />
            <Route
              path="contracts/new"
              element={
                <ProtectedRoute allowedRoles={['Sales', 'Admin']}>
                  <CreateContractPage />
                </ProtectedRoute>
              }
            />
            <Route path="contracts/:id" element={<ContractDetailPage />} />
            <Route
              path="contracts/:id/edit"
              element={
                <ProtectedRoute allowedRoles={['Sales', 'Admin']}>
                  <EditContractPage />
                </ProtectedRoute>
              }
            />

            <Route path="customers" element={<CustomersPage />} />
            <Route path="customers/:id" element={<CustomerDetailPage />} />
            <Route path="price-lists" element={<PriceListsPage />} />
            <Route
              path="price-lists/new"
              element={
                <ProtectedRoute allowedRoles={['Sales', 'Admin']}>
                  <PriceListFormPage />
                </ProtectedRoute>
              }
            />
            <Route path="price-lists/:id" element={<PriceListDetailPage />} />
            <Route
              path="price-lists/:id/edit"
              element={
                <ProtectedRoute allowedRoles={['Sales', 'Admin']}>
                  <PriceListFormPage />
                </ProtectedRoute>
              }
            />
            <Route path="actual-volumes" element={<ActualVolumesPage />} />
            <Route
              path="actual-volumes/new"
              element={
                <ProtectedRoute allowedRoles={['Operations', 'Admin']}>
                  <ActualVolumeFormPage />
                </ProtectedRoute>
              }
            />
            <Route
              path="actual-volumes/:id"
              element={<ActualVolumeDetailPage />}
            />
            <Route
              path="actual-volumes/:id/edit"
              element={
                <ProtectedRoute allowedRoles={['Operations', 'Admin']}>
                  <ActualVolumeFormPage />
                </ProtectedRoute>
              }
            />
            <Route path="approvals" element={<ApprovalsInboxPage />} />
            <Route path="notifications" element={<NotificationsPage />} />

            <Route
              path="audit-logs"
              element={
                <ProtectedRoute allowedRoles={['Management', 'Admin']}>
                  <AuditLogsPage />
                </ProtectedRoute>
              }
            />

            <Route
              path="admin/users"
              element={
                <ProtectedRoute allowedRoles={['Admin']}>
                  <UsersAdminPage />
                </ProtectedRoute>
              }
            />

            <Route
              path="admin/workflows"
              element={
                <ProtectedRoute allowedRoles={['Admin']}>
                  <WorkflowsAdminPage />
                </ProtectedRoute>
              }
            />

            <Route
              path="admin/outbox"
              element={
                <ProtectedRoute allowedRoles={['Admin']}>
                  <OutboxAdminPage />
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
