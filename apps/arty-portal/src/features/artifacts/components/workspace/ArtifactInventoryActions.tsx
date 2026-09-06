import ArchiveRoundedIcon from '@mui/icons-material/ArchiveRounded'
import ContentCopyRoundedIcon from '@mui/icons-material/ContentCopyRounded'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import EditOutlinedIcon from '@mui/icons-material/EditOutlined'
import MoreHorizRoundedIcon from '@mui/icons-material/MoreHorizRounded'
import OpenInNewRoundedIcon from '@mui/icons-material/OpenInNewRounded'
import RestoreRoundedIcon from '@mui/icons-material/RestoreRounded'
import RestoreFromTrashRoundedIcon from '@mui/icons-material/RestoreFromTrashRounded'

import {
  IconButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Tooltip,
} from '@mui/material'

import {
  useState,
  type MouseEvent,
} from 'react'

type Props = {
  onOpen?: () => void
  onEdit?: () => void
  onDuplicate?: () => void
  onArchive?: () => void
  onRestore?: () => void
  onDelete?: () => void
  onRestoreDeleted?: () => void
}

export default function ArtifactInventoryActions(
  props: Props,
) {
  const [
    anchorEl,
    setAnchorEl,
  ] =
    useState<HTMLElement | null>(
      null,
    )

  const open =
    Boolean(anchorEl)

  const hasActions =
    Boolean(
      props.onOpen ||
      props.onEdit ||
      props.onDuplicate ||
      props.onArchive ||
      props.onRestore ||
      props.onDelete ||
      props.onRestoreDeleted,
    )

  if (!hasActions) {
    return null
  }

  function invoke(
    event: MouseEvent<HTMLElement>,
    action: (() => void) | undefined,
  ) {
    event.stopPropagation()
    setAnchorEl(null)
    action?.()
  }

  return (
    <>
      <Tooltip title="Artifact actions">
        <IconButton
          size="small"
          aria-label="Artifact actions"
          aria-haspopup="menu"
          aria-expanded={
            open
              ? 'true'
              : undefined
          }
          onClick={
            event => {
              event.stopPropagation()

              setAnchorEl(
                event.currentTarget,
              )
            }
          }
        >
          <MoreHorizRoundedIcon
            fontSize="small"
          />
        </IconButton>
      </Tooltip>

      <Menu
        anchorEl={anchorEl}
        open={open}
        onClose={() =>
          setAnchorEl(null)
        }
      >
        {props.onOpen && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onOpen,
                )
            }
          >
            <ListItemIcon>
              <OpenInNewRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Open
            </ListItemText>
          </MenuItem>
        )}

        {props.onEdit && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onEdit,
                )
            }
          >
            <ListItemIcon>
              <EditOutlinedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Edit
            </ListItemText>
          </MenuItem>
        )}

        {props.onDuplicate && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onDuplicate,
                )
            }
          >
            <ListItemIcon>
              <ContentCopyRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Duplicate
            </ListItemText>
          </MenuItem>
        )}
        {props.onArchive && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onArchive,
                )
            }
          >
            <ListItemIcon>
              <ArchiveRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Archive
            </ListItemText>
          </MenuItem>
        )}

        {props.onRestore && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onRestore,
                )
            }
          >
            <ListItemIcon>
              <RestoreRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Restore
            </ListItemText>
          </MenuItem>
        )}

        {props.onDelete && (
          <MenuItem
            sx={{
              color:
                'error.main',
            }}
            onClick={
              event =>
                invoke(
                  event,
                  props.onDelete,
                )
            }
          >
            <ListItemIcon
              sx={{
                color:
                  'error.main',
              }}
            >
              <DeleteOutlineRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Delete
            </ListItemText>
          </MenuItem>
        )}

        {props.onRestoreDeleted && (
          <MenuItem
            onClick={
              event =>
                invoke(
                  event,
                  props.onRestoreDeleted,
                )
            }
          >
            <ListItemIcon>
              <RestoreFromTrashRoundedIcon
                fontSize="small"
              />
            </ListItemIcon>

            <ListItemText>
              Restore Deleted
            </ListItemText>
          </MenuItem>
        )}
      </Menu>
    </>
  )
}
