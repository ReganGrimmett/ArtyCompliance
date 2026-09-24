import type {
  ReactNode,
} from 'react'

import {
  Alert,
  Box,
  Button,
  Chip,
  Paper,
  Stack,
  Tab,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tabs,
  Typography,
} from '@mui/material'

import {
  validComplianceInventoryRecordId,
  type ComplianceInventoryDetailArea,
} from '../../models/complianceOperationsInventoryDetailModel'

import type {
  ComplianceInventoryDetailJsonObject,
  ComplianceOperationsInventoryDetailResponse,
} from '../../../../services/api/complianceOperationsInventoryDetail'

import {
  complianceSourceLabel,
} from '../../models/complianceOperationsWorkspaceGuiModel'
import {
  complianceInventoryClassificationLabel,
  complianceInventoryHumanLabel,
  complianceInventoryStatusPresentation,
} from '../../models/complianceOperationsInventoryPresentationModel'
type JsonObject =
  ComplianceInventoryDetailJsonObject

type Props = {
  detail:
    ComplianceOperationsInventoryDetailResponse
  activeTab: string
  onTabChange:
    (tab: string) => void
  onOpenInventoryRecord:
    (
      area:
        ComplianceInventoryDetailArea,
      recordId: string,
    ) => void
}

type FieldSpec = {
  label: string
  key: string
  kind?:
    | 'text'
    | 'date'
    | 'status'
    | 'boolean'
}

type TableColumn = FieldSpec & {
  linkArea?:
    ComplianceInventoryDetailArea
  linkIdKey?: string
}

function object(
  value: unknown,
): value is JsonObject {
  return (
    value !==
      null &&
    typeof value ===
      'object' &&
    !Array.isArray(
      value,
    )
  )
}

function asObject(
  value: unknown,
): JsonObject {
  return object(
    value,
  )
    ? value
    : {}
}

function rows(
  value: unknown,
) {
  return Array.isArray(
    value,
  )
    ? value.filter(
        object,
      )
    : []
}

function strings(
  value: unknown,
) {
  return Array.isArray(
    value,
  )
    ? value.filter(
        (
          item,
        ): item is string =>
          typeof item ===
            'string' &&
          item.trim().length >
            0,
      )
    : []
}

function text(
  value: unknown,
) {
  if (
    typeof value ===
      'string' &&
    value.trim().length >
      0
  ) {
    return value
  }

  if (
    typeof value ===
      'number' &&
    Number.isFinite(
      value,
    )
  ) {
    return value.toLocaleString()
  }

  return null
}

function dateText(
  value: unknown,
) {
  if (
    typeof value !==
      'string' ||
    !Number.isFinite(
      Date.parse(
        value,
      ),
    )
  ) {
    return null
  }

  return new Intl.DateTimeFormat(
    undefined,
    {
      dateStyle:
        'medium',
      timeStyle:
        'short',
    },
  ).format(
    new Date(
      value,
    ),
  )
}

function booleanText(
  value: unknown,
) {
  return value ===
    true
    ? 'Yes'
    : value ===
        false
      ? 'No'
      : null
}

function displayValue(
  value: unknown,
  kind:
    FieldSpec['kind'] =
      'text',
): ReactNode {
  if (
    value ===
      null ||
    value ===
      undefined ||
    value ===
      ''
  ) {
    return 'Not available'
  }

  if (
    kind ===
    'date'
  ) {
    return dateText(
      value,
    ) ??
    'Not available'
  }

  if (
    kind ===
    'boolean'
  ) {
    return booleanText(
      value,
    ) ??
    'Not available'
  }

  if (
    kind ===
    'status'
  ) {
    const presentation =
      complianceInventoryStatusPresentation(
        value,
      )

    return (
      <Chip
        size="small"
        variant="outlined"
        color={
          presentation.tone
        }
        label={
          presentation.label
        }
        aria-label={`Status: ${presentation.label}`}
      />
    )
  }

  if (
    Array.isArray(
      value,
    )
  ) {
    const values =
      strings(
        value,
      )

    return values.length >
      0
      ? values.join(
          ', ',
        )
      : 'Not available'
  }

  return text(
    value,
  ) ??
  'Not available'
}
function field(
  value: unknown,
  key: string,
  kind?:
    FieldSpec['kind'],
) {
  const source =
    asObject(
      value,
    )

  const raw =
    source[
      key
    ]

  if (
    typeof raw ===
      'string' &&
    key
      .toLowerCase()
      .includes(
        'classification',
      )
  ) {
    const label =
      complianceInventoryClassificationLabel(
        raw,
      )

    return (
      <Chip
        size="small"
        variant="outlined"
        label={
          label
        }
        aria-label={`Classification: ${label}`}
      />
    )
  }

  return displayValue(
    raw,
    kind,
  )
}
function recordKey(
  row: JsonObject,
  index: number,
) {
  for (
    const key
    of [
      'id',
      'groupId',
      'assignmentId',
      'profileId',
      'productId',
      'versionId',
      'installationId',
      'itemId',
      'membershipId',
      'ownerRelationshipId',
      'bindingId',
    ]
  ) {
    const value =
      row[
        key
      ]

    if (
      typeof value ===
        'string' &&
      value.length >
        0
    ) {
      return `${key}-${value}`
    }
  }

  return `inventory-detail-row-${index}`
}

function InventoryLink(
  props: {
    area:
      ComplianceInventoryDetailArea
    recordId: unknown
    label: ReactNode
    onOpen:
      Props[
        'onOpenInventoryRecord'
      ]
  },
) {
  if (
    typeof props.recordId !==
      'string' ||
    !validComplianceInventoryRecordId(
      props.recordId,
    )
  ) {
    return (
      <>
        {props.label}
      </>
    )
  }

  return (
    <Button
      size="small"
      variant="text"
      sx={{
        px:
          0,
        minWidth:
          0,
        justifyContent:
          'flex-start',
        textTransform:
          'none',
      }}
      onClick={() =>
        props.onOpen(
          props.area,
          props.recordId as string,
        )
      }
    >
      {props.label}
    </Button>
  )
}

function SectionFrame(
  props: {
    title: string
    caption?: string
    children: ReactNode
  },
) {
  return (
    <Paper
      variant="outlined"
      sx={{
        minWidth:
          0,
        p: {
          xs:
            1.5,
          md:
            2,
        },
      }}
    >
      <Stack
        spacing={1.5}
      >
        <Box>
          <Typography
            variant="h6"
            sx={{
              fontWeight:
                800,
            }}
          >
            {props.title}
          </Typography>

          {props.caption && (
            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.25,
              }}
            >
              {props.caption}
            </Typography>
          )}
        </Box>

        {props.children}
      </Stack>
    </Paper>
  )
}

function FieldGrid(
  props: {
    source: unknown
    fields:
      readonly FieldSpec[]
  },
) {
  return (
    <Box
      sx={{
        display:
          'grid',
        gridTemplateColumns: {
          xs:
            '1fr',
          sm:
            'repeat(2,minmax(0,1fr))',
          xl:
            'repeat(3,minmax(0,1fr))',
        },
        gap:
          1,
      }}
    >
      {props.fields.map(
        item => (
          <Box
            key={
              item.label
            }
            sx={{
              minWidth:
                0,
              p:
                1.25,
              border:
                1,
              borderColor:
                'divider',
              borderRadius:
                1,
            }}
          >
            <Typography
              variant="caption"
              color="text.secondary"
              sx={{
                display:
                  'block',
                fontWeight:
                  700,
              }}
            >
              {item.label}
            </Typography>

            <Typography
              component="div"
              variant="body2"
              sx={{
                mt:
                  0.4,
                fontWeight:
                  650,
                overflowWrap:
                  'anywhere',
              }}
            >
              {
                field(
                  props.source,
                  item.key,
                  item.kind,
                )
              }
            </Typography>
          </Box>
        ),
      )}
    </Box>
  )
}

function DataTable(
  props: {
    ariaLabel: string
    value: unknown
    columns:
      readonly TableColumn[]
    emptyMessage: string
    onOpen:
      Props[
        'onOpenInventoryRecord'
      ]
  },
) {
  const data =
    rows(
      props.value,
    )

  return (
    <TableContainer
      component="div"
      role="region"
      tabIndex={0}
      aria-label={
        `${props.ariaLabel} scroll region`
      }
      sx={{
        maxWidth:
          '100%',
        overflowX:
          'auto',
      }}
    >
      <Table
        size="small"
        aria-label={
          props.ariaLabel
        }
        sx={{
          minWidth:
            Math.max(
              640,
              props.columns.length *
                150,
            ),
        }}
      >
        <TableHead>
          <TableRow>
            {props.columns.map(
              column => (
                <TableCell
                  key={
                    column.label
                  }
                  sx={{
                    whiteSpace:
                      'nowrap',
                    fontWeight:
                      750,
                  }}
                >
                  {
                    column.label
                  }
                </TableCell>
              ),
            )}
          </TableRow>
        </TableHead>

        <TableBody>
          {data.map(
            (
              row,
              index,
            ) => (
              <TableRow
                key={
                  recordKey(
                    row,
                    index,
                  )
                }
                hover
              >
                {props.columns.map(
                  column => {
                    const rendered =
                      field(
                        row,
                        column.key,
                        column.kind,
                      )

                    return (
                      <TableCell
                        key={
                          column.label
                        }
                        sx={{
                          verticalAlign:
                            'top',
                        }}
                      >
                        {column.linkArea &&
                          column.linkIdKey
                          ? (
                            <InventoryLink
                              area={
                                column.linkArea
                              }
                              recordId={
                                row[
                                  column
                                    .linkIdKey
                                ]
                              }
                              label={
                                rendered
                              }
                              onOpen={
                                props.onOpen
                              }
                            />
                            )
                          : rendered}
                      </TableCell>
                    )
                  },
                )}
              </TableRow>
            ),
          )}

          {data.length ===
            0 && (
            <TableRow>
              <TableCell
                colSpan={
                  props
                    .columns
                    .length
                }
                align="center"
                sx={{
                  py:
                    4,
                }}
              >
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  {
                    props
                      .emptyMessage
                  }
                </Typography>
              </TableCell>
            </TableRow>
          )}
        </TableBody>
      </Table>
    </TableContainer>
  )
}

const changeColumns:
  readonly TableColumn[] = [
    {
      label:
        'Change',
      key:
        'friendlyNumber',
    },
    {
      label:
        'Title',
      key:
        'title',
    },
    {
      label:
        'Type',
      key:
        'changeType',
    },
    {
      label:
        'Status',
      key:
        'status',
      kind:
        'status',
    },
    {
      label:
        'Due',
      key:
        'dueAtUtc',
      kind:
        'date',
    },
    {
      label:
        'Updated',
      key:
        'updatedAtUtc',
      kind:
        'date',
    },
  ]

const reviewColumns:
  readonly TableColumn[] = [
    {
      label:
        'Review',
      key:
        'friendlyNumber',
    },
    {
      label:
        'Title',
      key:
        'title',
    },
    {
      label:
        'Status',
      key:
        'reviewStatus',
      kind:
        'status',
    },
    {
      label:
        'Disposition',
      key:
        'disposition',
      kind:
        'status',
    },
    {
      label:
        'Due',
      key:
        'dueAtUtc',
      kind:
        'date',
    },
    {
      label:
        'Updated',
      key:
        'updatedAtUtc',
      kind:
        'date',
    },
  ]

const linkedWorkColumns:
  readonly TableColumn[] = [
    {
      label:
        'Kind',
      key:
        'kind',
      kind:
        'status',
    },
    {
      label:
        'Record ID',
      key:
        'id',
    },
    {
      label:
        'Association',
      key:
        'associationSource',
    },
  ]

const technicalSourceFields =
  [
    {
      label:
        'Source Authority',
      key:
        'sourceAuthorityKey',
    },
    {
      label:
        'Source Object ID',
      key:
        'sourceObjectId',
    },
    {
      label:
        'Binding ID',
      key:
        'bindingId',
    },
    {
      label:
        'Canonical Object ID',
      key:
        'canonicalObjectId',
    },
    {
      label:
        'Connection ID',
      key:
        'connectionId',
    },
    {
      label:
        'Connection Version ID',
      key:
        'connectionVersionId',
    },
    {
      label:
        'Sync Run ID',
      key:
        'syncRunId',
    },
    {
      label:
        'Observation ID',
      key:
        'latestObservationId',
    },
    {
      label:
        'Source Event ID',
      key:
        'sourceEventId',
    },
    {
      label:
        'Source Version',
      key:
        'sourceVersion',
    },
    {
      label:
        'Match Method',
      key:
        'matchMethod',
    },
    {
      label:
        'Match Confidence',
      key:
        'matchConfidence',
    },
    {
      label:
        'Binding Version',
      key:
        'version',
    },
    {
      label:
        'Source Modified',
      key:
        'sourceModifiedAtUtc',
    },
    {
      label:
        'Observed',
      key:
        'observedAtUtc',
    },
    {
      label:
        'Ingested',
      key:
        'ingestedAtUtc',
    },
  ] as const

function SourceDetailField(
  props: {
    label: string
    value: ReactNode
  },
) {
  return (
    <Box
      sx={{
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          fontWeight:
            700,
        }}
      >
        {props.label}
      </Typography>

      <Box
        sx={{
          mt:
            0.25,
          minWidth:
            0,
          overflowWrap:
            'anywhere',
        }}
      >
        {props.value}
      </Box>
    </Box>
  )
}

function copySourceTechnicalValue(
  value: string,
) {
  if (
    typeof navigator ===
      'undefined' ||
    !navigator.clipboard ||
    typeof navigator.clipboard.writeText !==
      'function'
  ) {
    return
  }

  void navigator.clipboard
    .writeText(
      value,
    )
    .catch(
      () =>
        undefined,
    )
}

function SourceDetailsSurface(
  props: {
    title: string
    caption: string
    value: unknown
    emptyMessage: string
  },
) {
  const sourceRows =
    rows(
      props.value,
    )

  return (
    <SectionFrame
      title={
        props.title
      }
      caption={
        props.caption
      }
    >
      {sourceRows.length ===
        0
        ? (
          <Alert
            severity="info"
            variant="outlined"
          >
            {
              props.emptyMessage
            }
          </Alert>
          )
        : (
          <Stack
            spacing={1.25}
          >
            {sourceRows.map(
              (
                row,
                index,
              ) => {
                const presentation =
                  asObject(
                    row.presentation,
                  )

                const sourceKey =
                  text(
                    row.sourceKey,
                  )

                const sourceSystem =
                  sourceKey
                    ? complianceSourceLabel(
                        sourceKey,
                      )
                    : 'Not available'

                const sourceObjectName =
                  text(
                    presentation
                      .sourceObjectName,
                  ) ??
                  'Not available'

                const objectType =
                  text(
                    presentation
                      .objectType,
                  ) ??
                  'Not available'

                const lastObserved =
                  displayValue(
                    presentation
                      .lastObservedAtUtc ??
                    row.latestObservedAtUtc,
                    'date',
                  )

                const healthVisibilityKnown =
                  typeof presentation
                    .healthVisible ===
                    'boolean'

                const healthVisible =
                  presentation
                    .healthVisible ===
                    true

                const lastSuccessfulSync =
                  !healthVisibilityKnown
                    ? 'Not available'
                    : healthVisible
                      ? displayValue(
                          presentation
                            .lastSuccessfulSyncAtUtc,
                          'date',
                        )
                      : 'Restricted'

                const sourceStatus =
                  healthVisible
                    ? text(
                        presentation
                          .sourceStatus,
                      )
                    : null

                const sourceStatusPresentation =
                  sourceStatus
                    ? complianceInventoryStatusPresentation(
                        sourceStatus,
                      )
                    : null

                const sourceStatusValue:
                  ReactNode =
                  !healthVisibilityKnown
                    ? 'Not available'
                    : !healthVisible
                      ? 'Restricted'
                      : sourceStatusPresentation
                        ? (
                          <Chip
                            size="small"
                            variant="outlined"
                            color={
                              sourceStatusPresentation
                                .tone
                            }
                            label={
                              sourceStatusPresentation
                                .label
                            }
                            aria-label={`Source Status: ${sourceStatusPresentation.label}`}
                          />
                          )
                        : 'Not available'

                const relationship =
                  text(
                    presentation
                      .relationship,
                  )

                const technicalValues =
                  technicalSourceFields
                    .map(
                      field => {
                        const value =
                          text(
                            row[
                              field.key
                            ],
                          )

                        return {
                          ...field,
                          value,
                        }
                      },
                    )
                    .filter(
                      (
                        field,
                      ): field is
                        typeof field & {
                          value: string
                        } =>
                        field.value !==
                        null,
                    )

                return (
                  <Paper
                    key={
                      recordKey(
                        row,
                        index,
                      )
                    }
                    variant="outlined"
                    sx={{
                      p: {
                        xs:
                          1.5,
                        md:
                          2,
                      },
                      minWidth:
                        0,
                    }}
                  >
                    <Stack
                      spacing={1.5}
                    >
                      <Stack
                        direction={{
                          xs:
                            'column',
                          sm:
                            'row',
                        }}
                        spacing={1}
                        useFlexGap
                        sx={{
                          alignItems: {
                            xs:
                              'flex-start',
                            sm:
                              'center',
                          },
                          justifyContent:
                            'space-between',
                          flexWrap:
                            'wrap',
                        }}
                      >
                        <Box
                          sx={{
                            minWidth:
                              0,
                          }}
                        >
                          <Typography
                            variant="subtitle1"
                            sx={{
                              fontWeight:
                                750,
                              overflowWrap:
                                'anywhere',
                            }}
                          >
                            {
                              sourceObjectName
                            }
                          </Typography>

                          <Typography
                            variant="body2"
                            color="text.secondary"
                          >
                            {
                              sourceSystem
                            } · {
                              objectType
                            }
                          </Typography>
                        </Box>

                        {
                          sourceStatusValue
                        }
                      </Stack>

                      <Box
                        sx={{
                          display:
                            'grid',
                          gridTemplateColumns: {
                            xs:
                              '1fr',
                            md:
                              'repeat(2, minmax(0, 1fr))',
                            xl:
                              'repeat(3, minmax(0, 1fr))',
                          },
                          gap:
                            1.5,
                        }}
                      >
                        <SourceDetailField
                          label="Source System"
                          value={
                            sourceSystem
                          }
                        />

                        <SourceDetailField
                          label="Source Object Name"
                          value={
                            sourceObjectName
                          }
                        />

                        <SourceDetailField
                          label="Object Type"
                          value={
                            objectType
                          }
                        />

                        <SourceDetailField
                          label="Last Observed"
                          value={
                            lastObserved
                          }
                        />

                        <SourceDetailField
                          label="Last Successful Sync"
                          value={
                            lastSuccessfulSync
                          }
                        />

                        <SourceDetailField
                          label="Source Status"
                          value={
                            sourceStatusValue
                          }
                        />

                        <SourceDetailField
                          label="Relevant Source Relationship"
                          value={
                            relationship
                              ? complianceInventoryHumanLabel(
                                  relationship,
                                )
                              : 'Not available'
                          }
                        />
                      </Box>

                      {technicalValues.length >
                        0 && (
                        <Box
                          component="details"
                          sx={{
                            borderTop:
                              1,
                            borderColor:
                              'divider',
                            pt:
                              1,
                          }}
                        >
                          <Box
                            component="summary"
                            sx={{
                              cursor:
                                'pointer',
                              fontWeight:
                                700,
                              userSelect:
                                'none',
                            }}
                          >
                            Technical Details
                          </Box>

                          <Box
                            sx={{
                              mt:
                                1.25,
                              display:
                                'grid',
                              gridTemplateColumns: {
                                xs:
                                  '1fr',
                                lg:
                                  'repeat(2, minmax(0, 1fr))',
                              },
                              gap:
                                1,
                            }}
                          >
                            {technicalValues.map(
                              field => (
                                <Stack
                                  key={
                                    field.key
                                  }
                                  direction="row"
                                  spacing={1}
                                  useFlexGap
                                  sx={{
                                    alignItems:
                                      'flex-start',
                                    justifyContent:
                                      'space-between',
                                    minWidth:
                                      0,
                                    borderBottom:
                                      1,
                                    borderColor:
                                      'divider',
                                    pb:
                                      0.75,
                                  }}
                                >
                                  <Box
                                    sx={{
                                      minWidth:
                                        0,
                                    }}
                                  >
                                    <Typography
                                      variant="caption"
                                      color="text.secondary"
                                      sx={{
                                        display:
                                          'block',
                                        fontWeight:
                                          700,
                                      }}
                                    >
                                      {
                                        field.label
                                      }
                                    </Typography>

                                    <Typography
                                      variant="body2"
                                      sx={{
                                        overflowWrap:
                                          'anywhere',
                                      }}
                                    >
                                      {
                                        field.value
                                      }
                                    </Typography>
                                  </Box>

                                  <Button
                                    size="small"
                                    variant="text"
                                    aria-label={`Copy ${field.label}`}
                                    onClick={() =>
                                      copySourceTechnicalValue(
                                        field.value,
                                      )
                                    }
                                  >
                                    Copy
                                  </Button>
                                </Stack>
                              ),
                            )}
                          </Box>
                        </Box>
                      )}
                    </Stack>
                  </Paper>
                )
              },
            )}
          </Stack>
          )}
    </SectionFrame>
  )
}
function StandardTable(
  props: {
    title: string
    value: unknown
    columns:
      readonly TableColumn[]
    emptyMessage: string
    onOpen:
      Props[
        'onOpenInventoryRecord'
      ]
    caption?: string
    ariaLabel?: string
  },
) {
  return (
    <SectionFrame
      title={
        props.title
      }
      caption={
        props.caption
      }
    >
      <DataTable
        ariaLabel={
          props.ariaLabel ??
          props.title
        }
        value={
          props.value
        }
        columns={
          props.columns
        }
        emptyMessage={
          props.emptyMessage
        }
        onOpen={
          props.onOpen
        }
      />
    </SectionFrame>
  )
}

function UserPanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'identity':
      return (
        <Stack
          spacing={1.5}
        >
          <SectionFrame
            title="Identity"
            caption="Identity values projected from authorized source data."
          >
            <FieldGrid
              source={
                data.identity
              }
              fields={[
                {
                  label:
                    'User Principal Name',
                  key:
                    'userPrincipalName',
                },
                {
                  label:
                    'Email',
                  key:
                    'email',
                },
                {
                  label:
                    'Source Created',
                  key:
                    'sourceCreatedAtUtc',
                  kind:
                    'date',
                },
              ]}
            />
          </SectionFrame>


        </Stack>
      )

    case 'source-details':
      return (
        <SourceDetailsSurface
          title="User Source Details"
          caption="Human-readable source provenance is shown first. Expand Technical Details only when identifiers are required for troubleshooting."
          value={
            data.sourceDetails
          }
          emptyMessage="No authorized User source details are available."
        />
      )
    case 'licenses':
      return (
        <StandardTable
          title="Licenses"
          value={
            data.licenses
          }
          columns={[
            {
              label:
                'License',
              key:
                'displayName',
            },
            {
              label:
                'SKU',
              key:
                'skuPartNumber',
            },
            {
              label:
                'State',
              key:
                'state',
              kind:
                'status',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No current licenses are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'groups':
      return (
        <StandardTable
          title="Groups"
          value={
            data.groups
          }
          columns={[
            {
              label:
                'Group',
              key:
                'displayName',
              linkArea:
                'groups',
              linkIdKey:
                'groupId',
            },
            {
              label:
                'Type',
              key:
                'groupType',
            },
            {
              label:
                'Membership',
              key:
                'membershipType',
            },
            {
              label:
                'Added',
              key:
                'addedAtSourceUtc',
              kind:
                'date',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized group memberships are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'privileged-access':
      return (
        <StandardTable
          title="Privileged Access"
          value={
            data.privilegedAccess
          }
          columns={[
            {
              label:
                'Role',
              key:
                'roleDisplayName',
              linkArea:
                'privileged-access',
              linkIdKey:
                'assignmentId',
            },
            {
              label:
                'State',
              key:
                'assignmentState',
              kind:
                'status',
            },
            {
              label:
                'Path',
              key:
                'assignmentPath',
            },
            {
              label:
                'Scope',
              key:
                'scopeDisplayName',
            },
            {
              label:
                'PIM',
              key:
                'isPimAssignment',
              kind:
                'boolean',
            },
            {
              label:
                'Expiration',
              key:
                'expirationUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized privileged assignments are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'devices': {
      const deviceSection =
        asObject(
          data.devices,
        )

      if (
        deviceSection
          .associationAvailable !==
        true
      ) {
        return (
          <Alert
            severity="info"
            variant="outlined"
          >
            Canonical User to Device association is not currently available. Arty does not infer device ownership from names, UPNs, or source observations.
          </Alert>
        )
      }

      const deviceIds =
        strings(
          deviceSection
            .deviceIds,
        )

      return (
        <SectionFrame
          title="Devices"
        >
          <Stack
            spacing={0.5}
          >
            {deviceIds.map(
              id => (
                <InventoryLink
                  key={
                    id
                  }
                  area="devices"
                  recordId={
                    id
                  }
                  label={
                    id
                  }
                  onOpen={
                    props.onOpenInventoryRecord
                  }
                />
              ),
            )}

            {deviceIds.length ===
              0 && (
              <Typography
                variant="body2"
                color="text.secondary"
              >
                No canonical Device associations are available.
              </Typography>
            )}
          </Stack>
        </SectionFrame>
      )
    }

    case 'sharepoint-access':
      return (
        <StandardTable
          title="SharePoint Access"
          value={
            data.sharePointAccess
          }
          columns={[
            {
              label:
                'Resource',
              key:
                'resourceDisplayName',
            },
            {
              label:
                'Kind',
              key:
                'resourceKind',
            },
            {
              label:
                'Source Resource',
              key:
                'sourceResourceId',
            },
            {
              label:
                'First Observed',
              key:
                'firstObservedAtUtc',
              kind:
                'date',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized SharePoint access relationships are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'sign-in-activity':
      return (
        <SectionFrame
          title="Sign-In Activity"
        >
          <FieldGrid
            source={
              data.signInActivity
            }
            fields={[
              {
                label:
                  'Last Interactive Sign-In',
                key:
                  'lastSignInAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Last Non-Interactive Sign-In',
                key:
                  'lastNonInteractiveSignInAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Source Created',
                key:
                  'sourceCreatedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized changes are available for this User."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this User."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'linked-work':
      return (
        <StandardTable
          title="Linked Work"
          value={
            data.linkedWork
          }
          columns={
            linkedWorkColumns
          }
          emptyMessage="No authorized linked work is available for this User."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'history':
      return (
        <StandardTable
          title="Classification History"
          value={
            data.history
          }
          columns={[
            {
              label:
                'Previous',
              key:
                'previousClassificationKey',
            },
            {
              label:
                'Classification',
              key:
                'classificationKey',
              kind:
                'status',
            },
            {
              label:
                'Reason',
              key:
                'reason',
            },
            {
              label:
                'Occurred',
              key:
                'occurredAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No classification history is available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    default:
      return (
        <SectionFrame
          title="Overview"
        >
          <FieldGrid
            source={
              data.overview
            }
            fields={[
              {
                label:
                  'Display Name',
                key:
                  'displayName',
              },
              {
                label:
                  'User Type',
                key:
                  'userType',
              },
              {
                label:
                  'Status',
                key:
                  'status',
                kind:
                  'status',
              },
              {
                label:
                  'Classification',
                key:
                  'classificationKey',
                kind:
                  'status',
              },
              {
                label:
                  'Department',
                key:
                  'department',
              },
              {
                label:
                  'First Observed',
                key:
                  'firstObservedAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Last Observed',
                key:
                  'lastObservedAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Updated',
                key:
                  'updatedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )
  }
}

function DevicePanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'identity-hardware':
      return (
        <SectionFrame
          title="Identity & Hardware"
          caption="Hardware and operating-system attributes observed from authorized sources."
        >
          <FieldGrid
            source={
              data.identityAndHardware
            }
            fields={[
              {
                label:
                  'Host Name',
                key:
                  'hostName',
              },
              {
                label:
                  'Operating System',
                key:
                  'operatingSystem',
              },
              {
                label:
                  'OS Version',
                key:
                  'operatingSystemVersion',
              },
              {
                label:
                  'Manufacturer',
                key:
                  'manufacturer',
              },
              {
                label:
                  'Model',
                key:
                  'model',
              },
              {
                label:
                  'Serial Number',
                key:
                  'serialNumber',
              },
              {
                label:
                  'Hardware UUID',
                key:
                  'hardwareUuid',
              },
              {
                label:
                  'Firmware',
                key:
                  'firmwareVersion',
              },
              {
                label:
                  'Compliance',
                key:
                  'complianceState',
                kind:
                  'status',
              },
              {
                label:
                  'Encryption',
                key:
                  'encryptionState',
                kind:
                  'status',
              },
              {
                label:
                  'Last Intune Check-In',
                key:
                  'intuneLastCheckInAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )

    case 'source-coverage':
      return (
        <StandardTable
          title="Source Coverage"
          caption="Expected versus observed source systems. Missing coverage is not inferred as absent inventory."
          value={
            asObject(
              data.sourceCoverage,
            ).sources
          }
          columns={[
            {
              label:
                'Source',
              key:
                'sourceKey',
            },
            {
              label:
                'Expected',
              key:
                'expected',
              kind:
                'boolean',
            },
            {
              label:
                'Observed',
              key:
                'observed',
              kind:
                'boolean',
            },
            {
              label:
                'Coverage Status',
              key:
                'status',
              kind:
                'status',
            },
          ]}
          emptyMessage="No source coverage records are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'intune':
    case 'defender':
    case 'entra':
    case 'azure': {
      const sourceRows =
        rows(
          data.sourceDetails,
        ).filter(
          row =>
            (
              text(
                row.sourceKey,
              )
                ?.toLowerCase()
                .includes(
                  props.activeTab
                    .toLowerCase(),
                ) ??
              false
            ),
        )

      const title =
        props.activeTab ===
          'entra'
          ? 'Entra'
          : props.activeTab
              .charAt(
                0,
              )
              .toUpperCase() +
            props.activeTab
              .slice(
                1,
              )

      return (
        <SourceDetailsSurface
          title={`${title} Source Details`}
          caption="Human-readable source provenance is shown first. Technical identifiers remain available only in the expandable Technical Details section."
          value={
            sourceRows
          }
          emptyMessage={`No ${title} source observation is available for this Device.`}
        />
      )
    }

    case 'software':
      return (
        <StandardTable
          title="Software"
          value={
            data.software
          }
          columns={[
            {
              label:
                'Software',
              key:
                'displayName',
              linkArea:
                'software',
              linkIdKey:
                'productId',
            },
            {
              label:
                'Publisher',
              key:
                'publisher',
            },
            {
              label:
                'Version',
              key:
                'displayVersion',
            },
            {
              label:
                'Product Status',
              key:
                'productGovernanceStatus',
              kind:
                'status',
            },
            {
              label:
                'Version Status',
              key:
                'versionGovernanceStatus',
              kind:
                'status',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized Software installation data is available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized changes are available for this Device."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this Device."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'linked-work':
      return (
        <StandardTable
          title="Findings / Linked Work"
          value={
            data.linkedWork
          }
          columns={
            linkedWorkColumns
          }
          emptyMessage="No authorized linked work is available for this Device."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'history':
      return (
        <StandardTable
          title="Classification History"
          value={
            data.history
          }
          columns={[
            {
              label:
                'Previous',
              key:
                'previousClassificationKey',
            },
            {
              label:
                'Classification',
              key:
                'classificationKey',
              kind:
                'status',
            },
            {
              label:
                'Reason',
              key:
                'reason',
            },
            {
              label:
                'Occurred',
              key:
                'occurredAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No Device classification history is available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    default: {
      const primaryUser =
        asObject(
          data.primaryUser,
        )

      return (
        <Stack
          spacing={1.5}
        >
          <SectionFrame
            title="Overview"
          >
            <FieldGrid
              source={
                data.overview
              }
              fields={[
                {
                  label:
                    'Device',
                  key:
                    'displayName',
                },
                {
                  label:
                    'Device Type',
                  key:
                    'deviceType',
                },
                {
                  label:
                    'Classification',
                  key:
                    'classificationKey',
                  kind:
                    'status',
                },
                {
                  label:
                    'First Observed',
                  key:
                    'firstObservedAtUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Last Observed',
                  key:
                    'lastObservedAtUtc',
                  kind:
                    'date',
                },
              ]}
            />
          </SectionFrame>

          <SectionFrame
            title="Device Found In"
            caption="Primary-user association is shown only when the authorized backend relationship is available."
          >
            <Stack
              spacing={1}
            >
              {primaryUser
                .associationAvailable ===
                  true
                ? (
                  <InventoryLink
                    area="users"
                    recordId={
                      primaryUser
                        .userId
                    }
                    label={
                      displayValue(
                        primaryUser
                          .displayName,
                      )
                    }
                    onOpen={
                      props.onOpenInventoryRecord
                    }
                  />
                  )
                : (
                  <Alert
                    severity="info"
                    variant="outlined"
                  >
                    User-to-device relationship data is unavailable. Arty does not infer ownership from source observations.
                  </Alert>
                  )}

              <FieldGrid
                source={
                  data.identityAndHardware
                }
                fields={[
                  {
                    label:
                      'Host Name',
                    key:
                      'hostName',
                  },
                  {
                    label:
                      'Operating System',
                    key:
                      'operatingSystem',
                  },
                  {
                    label:
                      'Compliance',
                    key:
                      'complianceState',
                    kind:
                      'status',
                  },
                  {
                    label:
                      'Encryption',
                    key:
                      'encryptionState',
                    kind:
                      'status',
                  },
                ]}
              />
            </Stack>
          </SectionFrame>
        </Stack>
      )
    }
  }
}

function GroupPanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'members': {
      const memberRows =
        [
          ...rows(
            data.userMembers,
          ),
          ...rows(
            data.nestedGroupMembers,
          ),
        ]

      return (
        <StandardTable
          title="Members"
          value={
            memberRows
          }
          columns={[
            {
              label:
                'Member',
              key:
                'displayName',
            },
            {
              label:
                'Kind',
              key:
                'memberKind',
            },
            {
              label:
                'UPN',
              key:
                'userPrincipalName',
            },
            {
              label:
                'Membership',
              key:
                'membershipType',
            },
            {
              label:
                'Added',
              key:
                'addedAtSourceUtc',
              kind:
                'date',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized Group members are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )
    }

    case 'owners':
      return (
        <StandardTable
          title="Owners"
          value={
            data.owners
          }
          columns={[
            {
              label:
                'Owner',
              key:
                'displayName',
              linkArea:
                'users',
              linkIdKey:
                'complianceUserId',
            },
            {
              label:
                'UPN',
              key:
                'userPrincipalName',
            },
            {
              label:
                'Last Observed',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized Group owners are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'privileged-assignments':
      return (
        <StandardTable
          title="Privileged Assignments"
          value={
            data.privilegedAssignments
          }
          columns={[
            {
              label:
                'User',
              key:
                'userDisplayName',
              linkArea:
                'users',
              linkIdKey:
                'complianceUserId',
            },
            {
              label:
                'Role',
              key:
                'roleDisplayName',
              linkArea:
                'privileged-access',
              linkIdKey:
                'assignmentId',
            },
            {
              label:
                'State',
              key:
                'assignmentState',
              kind:
                'status',
            },
            {
              label:
                'Path',
              key:
                'assignmentPath',
            },
            {
              label:
                'Scope',
              key:
                'scopeDisplayName',
            },
            {
              label:
                'Expiration',
              key:
                'expirationUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized privileged assignments are available for this Group."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'sharepoint-access':
      return (
        <Alert
          severity="info"
          variant="outlined"
        >
          Group SharePoint access is not present in the current authorized detail projection. Arty does not fabricate this relationship from source observations.
        </Alert>
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized Group changes are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this Group."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'source-details':
      return (
        <SourceDetailsSurface
          title="Group Source Details"
          caption="Group source records and related membership, ownership, and SharePoint relationships are presented using administrator-readable provenance."
          value={
            data.sourceDetails
          }
          emptyMessage="No authorized Group source details are available."
        />
      )

    default:
      return (
        <SectionFrame
          title="Overview"
        >
          <FieldGrid
            source={
              data.overview
            }
            fields={[
              {
                label:
                  'Group',
                key:
                  'displayName',
              },
              {
                label:
                  'Group Type',
                key:
                  'groupType',
              },
              {
                label:
                  'Membership Type',
                key:
                  'membershipType',
              },
              {
                label:
                  'Email',
                key:
                  'email',
              },
              {
                label:
                  'Role Assignable',
                key:
                  'isRoleAssignable',
                kind:
                  'boolean',
              },
              {
                label:
                  'Security Enabled',
                key:
                  'isSecurityEnabled',
                kind:
                  'boolean',
              },
              {
                label:
                  'First Observed',
                key:
                  'firstObservedAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Last Observed',
                key:
                  'lastObservedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )
  }
}

function PrivilegedPanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'user':
      return (
        <SectionFrame
          title="User"
        >
          <Stack
            spacing={1}
          >
            <InventoryLink
              area="users"
              recordId={
                asObject(
                  data.user,
                )
                  .complianceUserId
              }
              label={
                displayValue(
                  asObject(
                    data.user,
                  )
                    .displayName ??
                  asObject(
                    data.user,
                  )
                    .userPrincipalName,
                )
              }
              onOpen={
                props.onOpenInventoryRecord
              }
            />

            <FieldGrid
              source={
                data.user
              }
              fields={[
                {
                  label:
                    'UPN',
                  key:
                    'userPrincipalName',
                },
              ]}
            />
          </Stack>
        </SectionFrame>
      )

    case 'group':
      return (
        <SectionFrame
          title="Group"
        >
          <Stack
            spacing={1}
          >
            {asObject(
              data.group,
            ).visible ===
              true
              ? (
                <InventoryLink
                  area="groups"
                  recordId={
                    asObject(
                      data.group,
                    )
                      .complianceGroupId
                  }
                  label={
                    displayValue(
                      asObject(
                        data.group,
                      )
                        .displayName,
                    )
                  }
                  onOpen={
                    props.onOpenInventoryRecord
                  }
                />
                )
              : (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Group details are restricted or this assignment is not group-based.
                </Typography>
                )}

            <FieldGrid
              source={
                data.group
              }
              fields={[
                {
                  label:
                    'Role Assignable',
                  key:
                    'isRoleAssignable',
                  kind:
                    'boolean',
                },
                {
                  label:
                    'Security Enabled',
                  key:
                    'isSecurityEnabled',
                  kind:
                    'boolean',
                },
              ]}
            />
          </Stack>
        </SectionFrame>
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized Privileged Access changes are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this assignment."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'linked-work':
      return (
        <StandardTable
          title="Linked Work"
          value={
            data.linkedWork
          }
          columns={
            linkedWorkColumns
          }
          emptyMessage="No authorized linked work is available for this assignment."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'source-details':
      return (
        <SourceDetailsSurface
          title="Privileged Access Source Details"
          caption="Governed assignment provenance is shown without making provider identifiers the primary information. PIM activation-session history is intentionally not part of this workspace."
          value={
            data.sourceDetails
          }
          emptyMessage="No authorized Privileged Access source details are available."
        />
      )

    default:
      return (
        <SectionFrame
          title="Privileged Assignment"
        >
          <FieldGrid
            source={
              data.overview
            }
            fields={[
              {
                label:
                  'Role',
                key:
                  'roleDisplayName',
              },
              {
                label:
                  'Assignment State',
                key:
                  'assignmentState',
                kind:
                  'status',
              },
              {
                label:
                  'Assignment Path',
                key:
                  'assignmentPath',
              },
              {
                label:
                  'Scope Type',
                key:
                  'scopeType',
              },
              {
                label:
                  'Scope',
                key:
                  'scopeDisplayName',
              },
              {
                label:
                  'PIM Assignment',
                key:
                  'isPimAssignment',
                kind:
                  'boolean',
              },
              {
                label:
                  'Assignment Date',
                key:
                  'assignmentDateUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Expiration',
                key:
                  'expirationUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Last Observed',
                key:
                  'lastObservedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )
  }
}

function ServiceAccountPanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'microsoft-observed':
      return (
        <SectionFrame
          title="Microsoft Observed Data"
          caption="Read-only source-backed identity data. Secrets and credential values are never displayed."
        >
          <FieldGrid
            source={
              data
            }
            fields={[
              {
                label:
                  'Display Name',
                key:
                  'displayName',
              },
              {
                label:
                  'UPN',
                key:
                  'userPrincipalName',
              },
              {
                label:
                  'Email',
                key:
                  'email',
              },
              {
                label:
                  'User Status',
                key:
                  'userStatus',
                kind:
                  'status',
              },
              {
                label:
                  'User Deleted',
                key:
                  'userDeleted',
                kind:
                  'boolean',
              },
              {
                label:
                  'Updated',
                key:
                  'updatedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )

    case 'arty-governance': {
      const businessOwner =
        asObject(
          data.businessOwner,
        )

      const technicalOwner =
        asObject(
          data.technicalOwner,
        )

      return (
        <Stack
          spacing={1.5}
        >
          <SectionFrame
            title="Arty Governance Data"
            caption="Governed Service Account metadata maintained in Arty. Editing remains separately permission gated."
          >
            <FieldGrid
              source={
                data
              }
              fields={[
                {
                  label:
                    'Detection Status',
                  key:
                    'detectionStatus',
                  kind:
                    'status',
                },
                {
                  label:
                    'Subtype',
                  key:
                    'subtype',
                },
                {
                  label:
                    'Purpose',
                  key:
                    'purpose',
                },
                {
                  label:
                    'Associated Application / Service',
                  key:
                    'associatedApplicationService',
                },
                {
                  label:
                    'Interactive Sign-In Allowed',
                  key:
                    'interactiveSignInAllowed',
                  kind:
                    'boolean',
                },
                {
                  label:
                    'Expected Privilege Level',
                  key:
                    'expectedPrivilegeLevel',
                },
                {
                  label:
                    'Expected Systems',
                  key:
                    'expectedSystems',
                },
                {
                  label:
                    'Expiration / Review Date',
                  key:
                    'expirationOrReviewDateUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Review Cadence',
                  key:
                    'reviewCadence',
                },
                {
                  label:
                    'Last Reviewed',
                  key:
                    'lastReviewedAtUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Next Review',
                  key:
                    'nextReviewAtUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Notes',
                  key:
                    'notes',
                },
                {
                  label:
                    'Exception / Justification',
                  key:
                    'exceptionJustification',
                },
              ]}
            />
          </SectionFrame>

          <SectionFrame
            title="Ownership"
          >
            <Stack
              direction={{
                xs:
                  'column',
                md:
                  'row',
              }}
              spacing={2}
            >
              <Box
                sx={{
                  flex:
                    1,
                  minWidth:
                    0,
                }}
              >
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    fontWeight:
                      700,
                  }}
                >
                  Business Owner
                </Typography>

                {businessOwner.visible ===
                  true
                  ? (
                    <InventoryLink
                      area="users"
                      recordId={
                        businessOwner
                          .userId
                      }
                      label={
                        displayValue(
                          businessOwner
                            .displayName ??
                          businessOwner
                            .userPrincipalName,
                        )
                      }
                      onOpen={
                        props.onOpenInventoryRecord
                      }
                    />
                    )
                  : (
                    <Typography
                      variant="body2"
                    >
                      Restricted or not assigned
                    </Typography>
                    )}
              </Box>

              <Box
                sx={{
                  flex:
                    1,
                  minWidth:
                    0,
                }}
              >
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    display:
                      'block',
                    fontWeight:
                      700,
                  }}
                >
                  Technical Owner
                </Typography>

                {technicalOwner.visible ===
                  true
                  ? (
                    <InventoryLink
                      area="users"
                      recordId={
                        technicalOwner
                          .userId
                      }
                      label={
                        displayValue(
                          technicalOwner
                            .displayName ??
                          technicalOwner
                            .userPrincipalName,
                        )
                      }
                      onOpen={
                        props.onOpenInventoryRecord
                      }
                    />
                    )
                  : (
                    <Typography
                      variant="body2"
                    >
                      Restricted or not assigned
                    </Typography>
                    )}
              </Box>
            </Stack>
          </SectionFrame>
        </Stack>
      )
    }

    case 'privileged-access':
      return (
        <StandardTable
          title="Privileged Access"
          value={
            data.privilegedAccess
          }
          columns={[
            {
              label:
                'Role',
              key:
                'roleDisplayName',
              linkArea:
                'privileged-access',
              linkIdKey:
                'assignmentId',
            },
            {
              label:
                'State',
              key:
                'assignmentState',
              kind:
                'status',
            },
            {
              label:
                'Path',
              key:
                'assignmentPath',
            },
            {
              label:
                'Group',
              key:
                'groupDisplayName',
              linkArea:
                'groups',
              linkIdKey:
                'complianceGroupId',
            },
            {
              label:
                'Scope',
              key:
                'scopeDisplayName',
            },
            {
              label:
                'Expiration',
              key:
                'expirationUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No authorized privileged assignments are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized Service Account changes are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this Service Account."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'linked-work':
      return (
        <StandardTable
          title="Linked Work"
          value={
            data.linkedWork
          }
          columns={
            linkedWorkColumns
          }
          emptyMessage="No authorized linked work is available for this Service Account."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'history':
      return (
        <Stack
          spacing={1.5}
        >
          <StandardTable
            title="Detection / Classification History"
            value={
              data.classificationHistory
            }
            columns={[
              {
                label:
                  'Previous Status',
                key:
                  'previousDetectionStatus',
              },
              {
                label:
                  'Status',
                key:
                  'detectionStatus',
                kind:
                  'status',
              },
              {
                label:
                  'Previous Subtype',
                key:
                  'previousSubtype',
              },
              {
                label:
                  'Subtype',
                key:
                  'subtype',
              },
              {
                label:
                  'Reason',
                key:
                  'reason',
              },
              {
                label:
                  'Occurred',
                key:
                  'occurredAtUtc',
                kind:
                  'date',
              },
            ]}
            emptyMessage="No detection or subtype history is available."
            onOpen={
              props.onOpenInventoryRecord
            }
          />

          <StandardTable
            title="Governance History"
            caption="Historical snapshots remain governed server-side; raw snapshot JSON is not rendered in this normal workspace."
            value={
              data.governanceHistory
            }
            columns={[
              {
                label:
                  'Reason',
                key:
                  'reason',
              },
              {
                label:
                  'Occurred',
                key:
                  'occurredAtUtc',
                kind:
                  'date',
              },
            ]}
            emptyMessage="No Service Account governance history is available."
            onOpen={
              props.onOpenInventoryRecord
            }
          />
        </Stack>
      )

    case 'source-details':
      return (
        <SourceDetailsSurface
          title="Service Account Source Details"
          caption="Source lineage is permission restricted. Credential secrets and raw provider payloads are never rendered."
          value={
            data.sourceDetails
          }
          emptyMessage="No authorized Service Account source details are available."
        />
      )

    default:
      return (
        <Stack
          spacing={1.5}
        >
          <SectionFrame
            title="Overview"
          >
            <FieldGrid
              source={
                data
              }
              fields={[
                {
                  label:
                    'Display Name',
                  key:
                    'displayName',
                },
                {
                  label:
                    'UPN',
                  key:
                    'userPrincipalName',
                },
                {
                  label:
                    'Detection Status',
                  key:
                    'detectionStatus',
                  kind:
                    'status',
                },
                {
                  label:
                    'Active',
                  key:
                    'isActive',
                  kind:
                    'boolean',
                },
                {
                  label:
                    'Subtype',
                  key:
                    'subtype',
                },
                {
                  label:
                    'Confirmed',
                  key:
                    'confirmedAtUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Last Reviewed',
                  key:
                    'lastReviewedAtUtc',
                  kind:
                    'date',
                },
                {
                  label:
                    'Next Review',
                  key:
                    'nextReviewAtUtc',
                  kind:
                    'date',
                },
              ]}
            />
          </SectionFrame>

          <SectionFrame
            title="Candidate Signals"
            caption="Signals explain why Arty identified this account as a Service Account candidate."
          >
            <Stack
              direction="row"
              spacing={0.75}
              useFlexGap
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              {strings(
                data.candidateSignals,
              ).map(
                signal => (
                  <Chip
                    key={
                      signal
                    }
                    size="small"
                    variant="outlined"
                    label={
                      signal
                    }
                  />
                ),
              )}

              {strings(
                data.candidateSignals,
              ).length ===
                0 && (
                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  No candidate signals are present.
                </Typography>
              )}
            </Stack>
          </SectionFrame>
        </Stack>
      )
  }
}

function SoftwarePanel(
  props: Props,
) {
  const data =
    props.detail.data

  switch (
    props.activeTab
  ) {
    case 'versions':
      return (
        <StandardTable
          title="Versions"
          value={
            data.versions
          }
          columns={[
            {
              label:
                'Version',
              key:
                'displayVersion',
            },
            {
              label:
                'Authorization',
              key:
                'governanceStatus',
              kind:
                'status',
            },
            {
              label:
                'Reason',
              key:
                'governanceReason',
            },
            {
              label:
                'Installations',
              key:
                'installationCount',
            },
            {
              label:
                'First Detected',
              key:
                'firstObservedAtUtc',
              kind:
                'date',
            },
            {
              label:
                'Last Detected',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No normalized Software versions are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'installed-devices':
      return (
        <StandardTable
          title="Installed Devices"
          value={
            data.installations
          }
          columns={[
            {
              label:
                'Device',
              key:
                'deviceDisplayName',
              linkArea:
                'devices',
              linkIdKey:
                'deviceId',
            },
            {
              label:
                'Version',
              key:
                'displayVersion',
            },
            {
              label:
                'Source',
              key:
                'sourceKey',
            },
            {
              label:
                'First Detected',
              key:
                'firstObservedAtUtc',
              kind:
                'date',
            },
            {
              label:
                'Last Detected',
              key:
                'lastObservedAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No current Software installations are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'authorization':
      return (
        <Stack
          spacing={1.5}
        >
          <SectionFrame
            title="Product Authorization"
            caption="Authorization state is governed in Arty. Mutation actions remain separately permission gated."
          >
            <FieldGrid
              source={
                data.overview
              }
              fields={[
                {
                  label:
                    'Software Product',
                  key:
                    'displayName',
                },
                {
                  label:
                    'Publisher',
                  key:
                    'publisher',
                },
                {
                  label:
                    'Authorization Status',
                  key:
                    'governanceStatus',
                  kind:
                    'status',
                },
                {
                  label:
                    'Governance Reason',
                  key:
                    'governanceReason',
                },
              ]}
            />
          </SectionFrame>

          <StandardTable
            title="Version Authorization"
            value={
              data.versions
            }
            columns={[
              {
                label:
                  'Version',
                key:
                  'displayVersion',
              },
              {
                label:
                  'Status',
                key:
                  'governanceStatus',
                kind:
                  'status',
              },
              {
                label:
                  'Reason',
                key:
                  'governanceReason',
              },
            ]}
            emptyMessage="No Software versions are available."
            onOpen={
              props.onOpenInventoryRecord
            }
          />
        </Stack>
      )

    case 'changes':
      return (
        <StandardTable
          title="Changes"
          value={
            data.changes
          }
          columns={
            changeColumns
          }
          emptyMessage="No authorized Software changes are available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'reviews':
      return (
        <StandardTable
          title="Reviews"
          value={
            data.reviews
          }
          columns={
            reviewColumns
          }
          emptyMessage="No authorized scheduled reviews are available for this Software product."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'findings': {
      const findings =
        rows(
          data.linkedWork,
        ).filter(
          row =>
            text(
              row.kind,
            )
              ?.toLowerCase() ===
            'finding',
        )

      return (
        <StandardTable
          title="Findings"
          value={
            findings
          }
          columns={
            linkedWorkColumns
          }
          emptyMessage="No linked Findings are available for this Software product."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )
    }

    case 'history':
      return (
        <StandardTable
          title="Authorization History"
          value={
            data.governanceHistory
          }
          columns={[
            {
              label:
                'Level',
              key:
                'governanceLevel',
            },
            {
              label:
                'Previous',
              key:
                'previousGovernanceStatus',
              kind:
                'status',
            },
            {
              label:
                'Status',
              key:
                'governanceStatus',
              kind:
                'status',
            },
            {
              label:
                'Reason',
              key:
                'governanceReason',
            },
            {
              label:
                'Occurred',
              key:
                'occurredAtUtc',
              kind:
                'date',
            },
          ]}
          emptyMessage="No Software governance history is available."
          onOpen={
            props.onOpenInventoryRecord
          }
        />
      )

    case 'source-details':
      return (
        <SourceDetailsSurface
          title="Software Source Details"
          caption="Product, version, and installation provenance is presented without promoting provider identifiers into the primary workspace."
          value={
            data.sourceDetails
          }
          emptyMessage="No authorized Software source details are available."
        />
      )

    default:
      return (
        <SectionFrame
          title="Overview"
        >
          <FieldGrid
            source={
              data.overview
            }
            fields={[
              {
                label:
                  'Software Product',
                key:
                  'displayName',
              },
              {
                label:
                  'Publisher',
                key:
                  'publisher',
              },
              {
                label:
                  'Normalized Key',
                key:
                  'normalizedKey',
              },
              {
                label:
                  'Authorization Status',
                key:
                  'governanceStatus',
                kind:
                  'status',
              },
              {
                label:
                  'Governance Reason',
                key:
                  'governanceReason',
              },
              {
                label:
                  'First Detected',
                key:
                  'firstObservedAtUtc',
                kind:
                  'date',
              },
              {
                label:
                  'Last Detected',
                key:
                  'lastObservedAtUtc',
                kind:
                  'date',
              },
            ]}
          />
        </SectionFrame>
      )
  }
}

function ActivePanel(
  props: Props,
) {
  switch (
    props.detail.area
  ) {
    case 'users':
      return (
        <UserPanel
          {...props}
        />
      )

    case 'devices':
      return (
        <DevicePanel
          {...props}
        />
      )

    case 'groups':
      return (
        <GroupPanel
          {...props}
        />
      )

    case 'privileged-access':
      return (
        <PrivilegedPanel
          {...props}
        />
      )

    case 'service-accounts':
      return (
        <ServiceAccountPanel
          {...props}
        />
      )

    case 'software':
      return (
        <SoftwarePanel
          {...props}
        />
      )
  }
}

export default function
  ComplianceOperationsInventoryDetailPanels(
    props: Props,
  ) {
  const activeSection =
    props.detail.sections.find(
      section =>
        section.key ===
        props.activeTab,
    )

  return (
    <Stack
      spacing={1.5}
    >
      <Paper
        component="nav"
        variant="outlined"
        aria-label="Inventory record detail sections"
        sx={{
          position:
            'sticky',
          top:
            72,
          zIndex:
            4,
          maxWidth:
            '100%',
          overflowX:
            'auto',
          bgcolor:
            'background.paper',
        }}
      >
        <Tabs
          value={
            props.activeTab
          }
          onChange={(
            _,
            value: string,
          ) =>
            props.onTabChange(
              value,
            )
          }
          variant="scrollable"
          scrollButtons="auto"
          allowScrollButtonsMobile
          aria-label="Inventory record tabs"
        >
          {props.detail.sections.map(
            section => (
              <Tab
                key={
                  section.key
                }
                value={
                  section.key
                }
                label={
                  section.label
                }
                aria-label={
                  `${section.label}: ${section.availability}`
                }
              />
            ),
          )}
        </Tabs>
      </Paper>

      {activeSection
        ?.availability ===
          'restricted' && (
        <Alert
          severity="info"
          variant="outlined"
        >
          This section is permission restricted for the current Compliance Operations target.
        </Alert>
      )}

      {activeSection
        ?.availability ===
          'unavailable' && (
        <Alert
          severity="info"
          variant="outlined"
        >
          This section is not present in the current canonical detail projection. Arty does not infer or fabricate missing relationships.
        </Alert>
      )}

      {(
        !activeSection ||
        activeSection
          .availability ===
          'available'
      ) && (
        <ActivePanel
          {...props}
        />
      )}
    </Stack>
  )
}
