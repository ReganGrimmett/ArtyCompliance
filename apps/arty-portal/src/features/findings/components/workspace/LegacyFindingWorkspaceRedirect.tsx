import {
  Navigate,
  useParams,
} from 'react-router-dom'

export default function
LegacyFindingWorkspaceRedirect() {
  const {
    findingId,
  } =
    useParams<{
      findingId:
        string
    }>()

  return (
    <Navigate
      to={
        findingId
          ? `/compliance/findings/finding/${encodeURIComponent(
              findingId,
            )}`
          : '/compliance/findings?view=findings'
      }
      replace
    />
  )
}
