import ArtimationRunnersPage, { ArtimationSettingsPage } from '../features/artimation/ArtimationOperationsPage'
import ArtimationSchedulesPage, { ArtimationScheduleDetailPage } from '../features/artimation/ArtimationSchedulesPage'
import ArtimationRunsPage, { ArtimationRunDetailPage } from '../features/artimation/ArtimationRunsPage'
import ArtimationConnectionsPage, { ArtimationConnectionDetailPage } from '../features/artimation/ArtimationConnectionsPage'
import ArtimationRecorderPage from '../features/artimation/ArtimationRecorderPage'
import ArtimationAutomationDrafts from '../features/artimation/ArtimationAutomationDrafts'
import ArtimationAutomationDraftDetail from '../features/artimation/ArtimationAutomationDraftDetail'
import ArtimationRecipeInventory from '../features/artimation/ArtimationRecipeInventory'
import ArtimationRecipeDetailPage from '../features/artimation/ArtimationRecipeDetail'
import ArtimationScriptLibrary from '../features/artimation/ArtimationScriptLibrary'
import ArtimationScriptDetailPage from '../features/artimation/ArtimationScriptDetail'
import ArtimationAutomationDetail from '../features/artimation/ArtimationAutomationDetail'
import ComplianceOperationsVulnerabilityWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsVulnerabilityWorkspacePage'
import ApplicationUsersPage from '../features/admin/users/ApplicationUsersPage'
import { SettingsHubRoute, RegisteredWorkspaceSettingsPage } from '../features/settings/WorkspaceSettingsNavigation'
import {
  createBrowserRouter,
  Navigate,
} from 'react-router-dom'

import AppLayout from '../components/layout/AppLayout'

import ProtectedRoute from '../auth/ProtectedRoute'
import PermissionRoute from '../auth/PermissionRoute'

import {
  artyPermissions,
} from '../auth/permissions'

import DashboardPage from '../features/dashboard/DashboardPage'
import OrganizationWorkspacePage from '../features/organizations/OrganizationWorkspacePage'
import ArtifactWorkspacePage from '../features/artifacts/components/workspace/ArtifactWorkspacePage'
import ArtifactDetailWorkspacePage from '../features/artifacts/components/workspace/ArtifactDetailWorkspacePage'
import ArtifactEditPage from '../features/artifacts/components/workspace/ArtifactEditPage'
import ArtifactCreationPage from '../features/artifacts/components/workspace/ArtifactCreationPage'
import ApplicabilityPage from '../features/applicability/ApplicabilityPage'
import AssessmentsPage from '../features/assessments/AssessmentsPage'
import AssessmentWorkspacePage from '../features/assessments/AssessmentWorkspacePage'
import AssessmentEvidencePage from '../features/evidence/AssessmentEvidencePage'
import FrameworkWorkspacePage from '../features/frameworks/components/workspace/FrameworkWorkspacePage'
import ReportsPage from '../features/reports/ReportsPage'
import ReportingWorkspacePage from '../features/reports/ReportingWorkspacePage'
import ProviderOperationsWorkspacePage from '../features/providerOperations/ProviderOperationsWorkspacePage'
import NotificationCenterPage from '../features/notifications/NotificationCenterPage'
import AutomationWorkspacePage from '../features/automation/AutomationWorkspacePage'
import CalendarWorkspacePage from '../features/calendar/CalendarWorkspacePage'
import ArtimationShell, { LegacyArtimationRedirect } from '../features/artimation/ArtimationShell'
import ArtimationWorkspacePage from '../features/artimation/ArtimationWorkspacePage'
import ArtimationAutomationWorkspacePage from '../features/artimation/ArtimationAutomationWorkspacePage'
import EvidenceWorkspacePage from '../features/evidence/components/workspace/EvidenceWorkspacePage'
import FindingDetailWorkspacePage from '../features/findings/FindingDetailWorkspacePage'
import ComplianceOperationsWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsWorkspacePage'
import ComplianceOperationsInventoryWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsInventoryWorkspacePage'
import ComplianceOperationsInventoryDetailWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsInventoryDetailWorkspacePage'
import ComplianceOperationsChangeReviewWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsChangeReviewWorkspacePage'
import ComplianceOperationsChangeReviewDetailWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsChangeReviewDetailWorkspacePage'
import ComplianceOperationsScheduledReviewWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsScheduledReviewWorkspacePage'
import ComplianceOperationsScheduledReviewDetailWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsScheduledReviewDetailWorkspacePage'
import ComplianceOperationsSettingsWorkspacePage from '../features/compliance/components/workspace/ComplianceOperationsSettingsWorkspacePage'
import TasksWorkspaceExperience from '../features/tasks/components/workspace/TasksWorkspaceExperience'
import TaskWorkspaceExperience from '../features/tasks/components/workspace/TaskWorkspaceExperience'
import LegacyTaskWorkspaceRedirect from '../features/tasks/components/workspace/LegacyTaskWorkspaceRedirect'
import FindingsPoamWorkspacePage from '../features/findings/components/workspace/FindingsPoamWorkspacePage'
import LegacyFindingWorkspaceRedirect from '../features/findings/components/workspace/LegacyFindingWorkspaceRedirect'
import POAMDetailWorkspacePage from '../features/poam/components/workspace/POAMDetailWorkspacePage'
import SSPWorkspacePage from '../features/ssp/components/workspace/SSPWorkspacePage'
import SettingsPage from '../features/settings/SettingsPage'
import LoginPage from '../features/auth/LoginPage'
import AuthTestPage from '../features/auth/AuthTestPage'
import AccessDeniedPage from '../features/errors/AccessDeniedPage'
import NotFoundPage from '../features/errors/NotFoundPage'

export const router =
  createBrowserRouter([
    {
      path: '/login',
      element: <LoginPage />,
    },
    {
      path: '/auth-test',
      element: <AuthTestPage />,
    },
    {
      path: '/',
      element: (
        <ProtectedRoute>
          <AppLayout />
        </ProtectedRoute>
      ),
      children: [
        {
          index: true,
          element: (
            <Navigate
              to="/dashboard"
              replace
            />
          ),
        },
        {
          path: 'dashboard',
          element:
            <DashboardPage />,
        },

        {
          path: 'organizations/:organizationId/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.organizationView
              }
            >
              <OrganizationWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'assessments',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .assessmentView
              }
            >
              <AssessmentsPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'assessments/:assessmentId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .assessmentView
              }
            >
              <AssessmentWorkspacePage />
            </PermissionRoute>
          ),
        },        {
          path: 'assessments/:assessmentId/evidence',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .artifactView
              }
            >
              <AssessmentEvidencePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'frameworks',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .frameworkView
              }
            >
              <FrameworkWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'artifacts',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .artifactView
              }
            >
              <ArtifactWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'artifacts/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactView
              }
            >
              <ArtifactWorkspacePage />
            </PermissionRoute>
          ),
        },
           {
          path: 'artifacts/create',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactUpload
              }
            >
              <ArtifactCreationPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'artifacts/:artifactId/edit',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactUpload
              }
            >
              <ArtifactEditPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'artifacts/:artifactId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactView
              }
            >
              <ArtifactDetailWorkspacePage />
            </PermissionRoute>
          ),
        },
     {
          path: 'evidence',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactView
              }
            >
              <EvidenceWorkspacePage />
            </PermissionRoute>
          ),
        },

        {
          path: 'evidence/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.artifactView
              }
            >
              <EvidenceWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/inventory',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsInventoryWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/inventory/:area/:recordId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsInventoryDetailWorkspacePage />
            </PermissionRoute>
          ),
        },

        {
          path: 'compliance/change-reviews',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsChangeReviewWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/change-reviews/:changeReviewId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsChangeReviewDetailWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/scheduled-reviews',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsScheduledReviewWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/scheduled-reviews/:scheduledReviewId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsScheduledReviewDetailWorkspacePage />
            </PermissionRoute>
          ),
        },

        {
          path: 'compliance/tasks',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.workView
              }
            >
              <TasksWorkspaceExperience />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/tasks/:workItemId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.workView
              }
            >
              <TaskWorkspaceExperience />
            </PermissionRoute>
          ),
        },
        {
          path: 'tasks',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.workView
              }
            >
              <Navigate
                to="/compliance/tasks"
                replace
              />
            </PermissionRoute>
          ),
        },
        {
          path: 'tasks/:workItemId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.workView
              }
            >
              <LegacyTaskWorkspaceRedirect />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/vulnerabilities',
          element: (
            <PermissionRoute permission={artyPermissions.complianceVulnerabilityViewShell}>
              <ComplianceOperationsVulnerabilityWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/settings',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <ComplianceOperationsSettingsWorkspacePage />
            </PermissionRoute>
          ),
        },

        {
          path: 'compliance/findings',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .complianceWorkspaceView
              }
            >
              <FindingsPoamWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/findings/finding/:findingId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.findingView
              }
            >
              <FindingDetailWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'compliance/findings/poam/:planId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.poamView
              }
            >
              <POAMDetailWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'findings',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.findingView
              }
            >
              <Navigate
                to="/compliance/findings?view=findings"
                replace
              />
            </PermissionRoute>
          ),
        },
        {
          path: 'findings/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.findingView
              }
            >
              <Navigate
                to="/compliance/findings?view=findings"
                replace
              />
            </PermissionRoute>
          ),
        },
        {
          path: 'findings/:findingId',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.findingView
              }
            >
              <LegacyFindingWorkspaceRedirect />
            </PermissionRoute>
          ),
        },
        {
          path: 'poam',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.poamView
              }
            >
              <Navigate
                to="/compliance/findings?view=poam"
                replace
              />
            </PermissionRoute>
          ),
        },
        {
          path: 'ssp',
          element: (
            <SSPWorkspacePage />
          ),
        },
        {
          path: 'frameworks/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions.frameworkView
              }
            >
              <Navigate
                to="/frameworks"
                replace
              />
            </PermissionRoute>
          ),
        },

        {
          path: 'applicability',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .applicabilityView
              }
            >
              <ApplicabilityPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'reports',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .reportView
              }
            >
              <ReportsPage />
            </PermissionRoute>
          ),
        },

        {
          path: 'reports/workspace',
          element: (
            <PermissionRoute
              permission={
                artyPermissions
                  .reportView
              }
            >
              <ReportingWorkspacePage />
            </PermissionRoute>
          ),
        },
        {
          path: 'provider-operations',
          element: (
            <ProviderOperationsWorkspacePage />
          ),
        },

        {
          path: 'notifications',
          element:
            <NotificationCenterPage />,
        },

        {
          path: 'automation',
          element:
            <AutomationWorkspacePage />,
        },

        {
          path: 'calendar',
          element:
            <CalendarWorkspacePage />,
        },

        {
          path: 'compliance/artimation',
          element: <ArtimationShell />,
          children: [
            { index: true, element: <ArtimationWorkspacePage /> },
            { path: 'automations', element: <ArtimationAutomationWorkspacePage /> },
            { path: 'automations/drafts', element: <ArtimationAutomationDrafts /> },
            { path: 'automations/drafts/new', element: <ArtimationAutomationDraftDetail /> },
            { path: 'automations/drafts/:definitionId', element: <ArtimationAutomationDraftDetail /> },
            { path: 'automations/:definitionId/versions/:versionId', element: <ArtimationAutomationDetail /> },
            { path: 'recipes', element: <ArtimationRecipeInventory /> },
            { path: 'recipes/:recipeId', element: <ArtimationRecipeDetailPage /> },
            { path: 'recipes/:recipeId/recording', element: <ArtimationRecorderPage /> },
            { path: 'runners', element: <ArtimationRunnersPage /> },
            { path: 'settings', element: <ArtimationSettingsPage /> },
            { path: 'schedules', element: <ArtimationSchedulesPage /> },
            { path: 'schedules/new', element: <ArtimationScheduleDetailPage /> },
            { path: 'schedules/:scheduleId', element: <ArtimationScheduleDetailPage /> },
            { path: 'runs', element: <ArtimationRunsPage /> },
            { path: 'runs/:runId', element: <ArtimationRunDetailPage /> },
            { path: 'connections', element: <ArtimationConnectionsPage /> },
            { path: 'connections/:connectionId', element: <ArtimationConnectionDetailPage /> },
            { path: 'scripts', element: <ArtimationScriptLibrary /> },
            { path: 'scripts/:scriptId', element: <ArtimationScriptDetailPage /> },
          ],
        },
        { path: 'artimation/*', element: <LegacyArtimationRedirect /> },

        {
          path: 'admin/users',
          element: (
            <PermissionRoute permission={artyPermissions.usersView}>
              <ApplicationUsersPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'admin/users/:userId',
          element: (
            <PermissionRoute permission={artyPermissions.usersView}>
              <ApplicationUsersPage />
            </PermissionRoute>
          ),
        },
        {
          path: 'settings',
          element: (
            <SettingsHubRoute>
              <SettingsPage />
            </SettingsHubRoute>
          ),
        },
        {
          path: 'settings/workspaces/:workspaceKey',
          element: (
            <SettingsHubRoute>
              <RegisteredWorkspaceSettingsPage />
            </SettingsHubRoute>
          ),
        },
        {
          path: 'access-denied',
          element:
            <AccessDeniedPage />,
        },
        {
          path: '*',
          element:
            <NotFoundPage />,
        },
      ],
    },
  ])
