import ArchiveOutlinedIcon from '@mui/icons-material/ArchiveOutlined'
import CheckCircleOutlineRoundedIcon from '@mui/icons-material/CheckCircleOutlineRounded'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined'
import ScheduleOutlinedIcon from '@mui/icons-material/ScheduleOutlined'

import {
  Chip,
  Tooltip,
} from '@mui/material'

import type {
  ArtifactInventoryItem,
} from './ArtifactInventoryItemModel'

import {
  resolveArtifactInventoryLifecycle,
} from './ArtifactInventoryLifecyclePresentation'

type Props = {
  item: ArtifactInventoryItem
}

export default function ArtifactInventoryLifecycleChip(
  props: Props,
) {
  const presentation =
    resolveArtifactInventoryLifecycle(
      props.item,
    )

  const icon =
    presentation.isDeleted
      ? (
          <DeleteOutlineRoundedIcon />
        )
      : presentation.isArchived
        ? (
            <ArchiveOutlinedIcon />
          )
        : presentation.color ===
            'success'
          ? (
              <CheckCircleOutlineRoundedIcon />
            )
          : presentation.color ===
              'warning'
            ? (
                <ScheduleOutlinedIcon />
              )
            : (
                <InfoOutlinedIcon />
              )

  return (
    <Tooltip
      title={
        presentation.description
      }
    >
      <Chip
        size="small"
        color={
          presentation.color
        }
        variant={
          presentation.variant
        }
        icon={
          icon
        }
        label={
          presentation.label
        }
        aria-label={
          `Lifecycle status: ${presentation.label}`
        }
        data-lifecycle-state={
          presentation.key
        }
        sx={{
          fontWeight:
            750,
          maxWidth:
            '100%',
          '& .MuiChip-label': {
            overflow:
              'hidden',
            textOverflow:
              'ellipsis',
          },
        }}
      />
    </Tooltip>
  )
}
