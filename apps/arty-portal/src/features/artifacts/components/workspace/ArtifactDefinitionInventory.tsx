import Inventory2OutlinedIcon from '@mui/icons-material/Inventory2Outlined'

import {
  Box,
  Paper,
  Stack,
  TablePagination,
  Typography,
} from '@mui/material'

import ArtifactInventoryCardGrid from './ArtifactInventoryCardGrid'
import ArtifactInventoryTable from './ArtifactInventoryTable'

import type {
  ArtifactInventoryItem,
} from './ArtifactInventoryItemModel'

import type {
  ArtifactInventorySort,
} from './ArtifactInventoryFilterModel'

import type {
  ArtifactWorkspaceTab,
} from '../../models/artifactWorkspaceRouteModel'

type Props = {
  items: ArtifactInventoryItem[]
  viewMode:
    | 'table'
    | 'card'
  density:
    | 'small'
    | 'medium'
    | 'large'
  sort: ArtifactInventorySort
  onSortChange:
    (value: ArtifactInventorySort) => void
  totalCount: number
  page: number
  pageSize: number
  onPageChange:
    (page: number) => void
  onPageSizeChange:
    (pageSize: number) => void
  onOpen?:
    (item: ArtifactInventoryItem) => void
  onOpenTab?:
    (
      item: ArtifactInventoryItem,
      tab: ArtifactWorkspaceTab,
    ) => void
  onEdit?:
    (item: ArtifactInventoryItem) => void
  onDuplicate?:
    (item: ArtifactInventoryItem) => void
  onArchive?:
    (item: ArtifactInventoryItem) => void
  onRestore?:
    (item: ArtifactInventoryItem) => void
  onDelete?:
    (item: ArtifactInventoryItem) => void
  onRestoreDeleted?:
    (item: ArtifactInventoryItem) => void
  onSelect?:
    (item: ArtifactInventoryItem) => void
}

export default function ArtifactDefinitionInventory(
  props: Props,
) {
  if (props.items.length === 0) {
    return (
      <Paper
        variant="outlined"
        data-testid="artifact-inventory-empty-state"
        sx={{
          px: {
            xs:
              2.5,
            md:
              4,
          },
          py: {
            xs:
              4,
            md:
              6,
          },
          borderRadius:
            3,
          borderStyle:
            'dashed',
          textAlign:
            'center',
        }}
      >
        <Box
          sx={{
            width:
              54,
            height:
              54,
            display:
              'grid',
            placeItems:
              'center',
            borderRadius:
              2.5,
            bgcolor:
              'action.hover',
            color:
              'primary.main',
            mx:
              'auto',
          }}
        >
          <Inventory2OutlinedIcon
            sx={{
              fontSize:
                30,
            }}
          />
        </Box>

        <Typography
          variant="h6"
          sx={{
            mt:
              1.5,
            fontWeight:
              800,
          }}
        >
          No Organization Artifacts found
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.75,
            maxWidth:
              620,
            mx:
              'auto',
            lineHeight:
              1.6,
          }}
        >
          Create an Organization Artifact or adjust the current search, filters, and lifecycle scope to display additional records.
        </Typography>
      </Paper>
    )
  }

  return (
    <Stack spacing={1.5}>
      {props.viewMode ===
        'table'
        ? (
          <ArtifactInventoryTable
            items={props.items}
            sort={props.sort}
            onSortChange={
              props.onSortChange
            }
            onOpen={props.onOpen}
            onOpenTab={
              props.onOpenTab
            }
            onEdit={props.onEdit}
            onDuplicate={
              props.onDuplicate
            }
            onArchive={
              props.onArchive
            }
            onRestore={
              props.onRestore
            }
            onDelete={
              props.onDelete
            }
            onRestoreDeleted={
              props.onRestoreDeleted
            }
            onSelect={
              props.onSelect
            }
          />
        )
        : (
          <ArtifactInventoryCardGrid
            items={props.items}
            density={
              props.density
            }
            onOpen={props.onOpen}
            onOpenTab={
              props.onOpenTab
            }
            onEdit={props.onEdit}
            onDuplicate={
              props.onDuplicate
            }
            onArchive={
              props.onArchive
            }
            onRestore={
              props.onRestore
            }
            onDelete={
              props.onDelete
            }
            onRestoreDeleted={
              props.onRestoreDeleted
            }
            onSelect={
              props.onSelect
            }
          />
        )}

      <TablePagination
        component="div"
        count={props.totalCount}
        page={props.page}
        rowsPerPage={
          props.pageSize
        }
        rowsPerPageOptions={[
          10,
          25,
          50,
          100,
        ]}
        onPageChange={
          (_, page) =>
            props.onPageChange(
              page,
            )
        }
        onRowsPerPageChange={
          event =>
            props.onPageSizeChange(
              Number(
                event.target.value,
              ),
            )
        }
        labelRowsPerPage="Artifacts per page"
      />
    </Stack>
  )
}
