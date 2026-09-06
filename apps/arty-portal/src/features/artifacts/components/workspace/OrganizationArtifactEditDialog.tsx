import {
  Dialog,
  DialogContent,
  DialogTitle,
} from '@mui/material'

import type {
  OrganizationArtifactDetail,
} from '../../../../services/api/organizationArtifacts'

import OrganizationArtifactEditForm from './OrganizationArtifactEditForm'

type Props = {
  open: boolean
  organizationId: string
  detail:
    OrganizationArtifactDetail | null
  onClose: () => void
  onSaved: (
    value:
      OrganizationArtifactDetail,
  ) => void
}

export default function OrganizationArtifactEditDialog(
  props: Props,
) {
  if (
    !props.open ||
    !props.detail
  ) {
    return null
  }

  return (
    <Dialog
      open
      fullWidth
      maxWidth="md"
      onClose={
        props.onClose
      }
    >
      <DialogTitle>
        Edit Organization Artifact
      </DialogTitle>

      <DialogContent dividers>
        <OrganizationArtifactEditForm
          key={
            props.detail.artifact
              .concurrencyToken
          }
          organizationId={
            props.organizationId
          }
          detail={
            props.detail
          }

          onSaved={
            props.onSaved
          }
          onCancel={
            props.onClose
          }
        />
      </DialogContent>
    </Dialog>
  )
}
