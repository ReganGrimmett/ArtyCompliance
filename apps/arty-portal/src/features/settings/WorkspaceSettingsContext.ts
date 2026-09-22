import { createContext, useContext } from 'react'
import type { WorkspaceSettingsAccess } from './workspaceSettingsRegistry'

export type WorkspaceSettingsCatalog = Readonly<{
  entries: readonly WorkspaceSettingsAccess[]
  loading: boolean
  error: string | null
  reload: () => void
}>

export const WorkspaceSettingsContext = createContext<WorkspaceSettingsCatalog | null>(null)

export function useWorkspaceSettingsCatalog() {
  const catalog = useContext(WorkspaceSettingsContext)
  if (!catalog) throw new Error('Workspace settings must be rendered within the application settings provider.')
  return catalog
}
