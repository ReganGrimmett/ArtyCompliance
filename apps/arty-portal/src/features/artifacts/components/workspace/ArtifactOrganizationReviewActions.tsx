import CheckRoundedIcon from '@mui/icons-material/CheckRounded'
import PublishRoundedIcon from '@mui/icons-material/PublishRounded'
import ReplayRoundedIcon from '@mui/icons-material/ReplayRounded'
import BlockRoundedIcon from '@mui/icons-material/BlockRounded'

import {
  Button,
  Chip,
  Stack,
} from '@mui/material'

import type {
  OrganizationArtifactPublicationStateResult,
  OrganizationArtifactReviewAction,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  publication:
    OrganizationArtifactPublicationStateResult | null
  canPublish: boolean
  canReview: boolean
  disabled?: boolean
  onAction: (
    action:
      OrganizationArtifactReviewAction,
  ) => void
}

export default function ArtifactOrganizationReviewActions(
  props: Props,
) {
  const state =
    props.publication
      ?.state ??
    'Loading'

  const canPublish =
    props.canPublish &&
    (
      state ===
        'Draft' ||
      state ===
        'Changes Requested' ||
      state ===
        'Declined'
    )

  const canDisposition =
    props.canReview &&
    state ===
      'Pending Approval' &&
    Boolean(
      props.publication
        ?.pendingRevisionId,
    )

  return (
    <Stack
      direction="row"
      spacing={1}
      useFlexGap
      aria-label="Artifact publication and review actions"
      data-testid="artifact-organization-review-actions"
      sx={{
        alignItems:
          'center',
        flexWrap:
          'wrap',
      }}
    >
      <Chip
        size="small"
        variant="outlined"
        label={
          `Publication: ${state}`
        }
      />

      {canPublish && (
        <Button
          variant="contained"
          startIcon={
            <PublishRoundedIcon />
          }
          disabled={
            props.disabled
          }
          onClick={() =>
            props.onAction(
              'publish',
            )
          }
        >
          Publish for Review
        </Button>
      )}

      {canDisposition && (
        <>
          <Button
            variant="outlined"
            startIcon={
              <ReplayRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'request-changes',
              )
            }
          >
            Request Changes
          </Button>

          <Button
            variant="outlined"
            color="error"
            startIcon={
              <BlockRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'reject',
              )
            }
          >
            Decline
          </Button>

          <Button
            variant="contained"
            startIcon={
              <CheckRoundedIcon />
            }
            disabled={
              props.disabled
            }
            onClick={() =>
              props.onAction(
                'approve',
              )
            }
          >
            Approve
          </Button>
        </>
      )}
    </Stack>
  )
}
