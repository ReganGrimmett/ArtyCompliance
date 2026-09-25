import {
  Navigate,
  useParams,
} from 'react-router-dom'

export default function LegacyTaskWorkspaceRedirect() {
  const {
    workItemId,
  } =
    useParams<{
      workItemId:
        string
    }>()

  return (
    <Navigate
      replace
      to={
        workItemId
          ? `/compliance/tasks/${encodeURIComponent(
              workItemId,
            )}`
          : '/compliance/tasks'
      }
    />
  )
}