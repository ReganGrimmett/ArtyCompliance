import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Alert,
  Box,
  Card,
  CardContent,
  Chip,
  Divider,
  Link,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import ExpandMoreRoundedIcon
  from '@mui/icons-material/ExpandMoreRounded'

import type {
  FrameworkDrilldownNodeDetail,
} from '../../../../../services/api/frameworks'

type Props = {
  node: FrameworkDrilldownNodeDetail
  variant?:
    | 'standard'
    | 'parent-control'
}

function isDomainType(
  value: string,
) {
  return (
    value === 'Domain' ||
    value === 'Family'
  )
}

function isControlType(
  value: string,
) {
  return (
    value === 'Control' ||
    value === 'Requirement'
  )
}

function isObjectiveType(
  value: string,
) {
  return (
    value === 'Objective' ||
    value === 'SubObjective'
  )
}

function hasText(
  value:
    string |
    null |
    undefined,
) {
  return Boolean(
    value?.trim(),
  )
}

function pageRange(
  start:
    number |
    null,
  end:
    number |
    null,
) {
  if (
    start ===
    null
  ) {
    return null
  }

  if (
    end !==
      null &&
    end !==
      start
  ) {
    return `${start}-${end}`
  }

  return String(
    start,
  )
}

function ContentBlock(
  props: {
    title: string
    value:
      string |
      null |
      undefined
    testId?: string
  },
) {
  if (
    !hasText(
      props.value,
    )
  ) {
    return null
  }

  return (
    <Paper
      variant="outlined"
      data-testid={
        props.testId
      }
      sx={{
        p:
          2.25,
        borderRadius:
          2,
      }}
    >
      <Typography
        variant="subtitle1"
        sx={{
          fontWeight:
            850,
          mb:
            1,
        }}
      >
        {props.title}
      </Typography>

      <Typography
        variant="body1"
        sx={{
          whiteSpace:
            'pre-wrap',
          overflowWrap:
            'anywhere',
          lineHeight:
            1.75,
        }}
      >
        {props.value}
      </Typography>
    </Paper>
  )
}

function CollapsibleContent(
  props: {
    title: string
    value:
      string |
      null |
      undefined
    pageLabel?:
      string |
      null
    testId: string
    missingMessage: string
    defaultExpanded?: boolean
  },
) {
  if (
    !hasText(
      props.value,
    )
  ) {
    return (
      <Paper
        variant="outlined"
        data-testid={
          props.testId
        }
        sx={{
          p:
            2,
          borderRadius:
            2,
        }}
      >
        <Typography
          variant="subtitle1"
          sx={{
            fontWeight:
              850,
            mb:
              1,
          }}
        >
          {props.title}
        </Typography>

        <Alert
          severity="warning"
          variant="outlined"
        >
          {props.missingMessage}
        </Alert>
      </Paper>
    )
  }

  return (
    <Accordion
      variant="outlined"
      disableGutters
      defaultExpanded={
        props.defaultExpanded
      }
      data-testid={
        props.testId
      }
      sx={{
        borderRadius:
          '8px !important',
        '&:before': {
          display:
            'none',
        },
      }}
    >
      <AccordionSummary
        expandIcon={
          <ExpandMoreRoundedIcon />
        }
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
            flexWrap:
              'wrap',
          }}
        >
          <Typography
            variant="subtitle1"
            sx={{
              fontWeight:
                850,
            }}
          >
            {props.title}
          </Typography>

          {props.pageLabel && (
            <Chip
              size="small"
              variant="outlined"
              label={
                `Source page ${props.pageLabel}`
              }
            />
          )}
        </Stack>
      </AccordionSummary>

      <AccordionDetails
        sx={{
          pt:
            0,
        }}
      >
        <Typography
          variant="body1"
          sx={{
            whiteSpace:
              'pre-wrap',
            overflowWrap:
              'anywhere',
            lineHeight:
              1.75,
          }}
        >
          {props.value}
        </Typography>
      </AccordionDetails>
    </Accordion>
  )
}

export default function FrameworkDrilldownNodeDetail(
  props: Props,
) {
  const {
    node,
    variant =
      'standard',
  } = props

  const isDomain =
    isDomainType(
      node.canonicalType,
    )

  const isControl =
    isControlType(
      node.canonicalType,
    )

  const isObjective =
    isObjectiveType(
      node.canonicalType,
    )

  const objectiveStatement =
    node.description ??
    node.title

  const discussionPage =
    node.discussionSourcePage !==
      null
      ? String(
          node
            .discussionSourcePage,
        )
      : null

  const furtherDiscussionPages =
    pageRange(
      node
        .furtherDiscussionSourcePageStart,
      node
        .furtherDiscussionSourcePageEnd,
    )

  const sourcePages =
    pageRange(
      node.sourcePageStart,
      node.sourcePageEnd,
    )

  const objectivePage =
    node.objectiveSourcePage ??
    node.sourcePageStart

  /*
   * STEP238IFD_LEGACY_CMMC_DISCUSSION_COMPATIBILITY
   *
   * Historical CMMC Framework Versions stored the NIST/CMMC
   * Discussion narrative in FrameworkNode.Guidance. Corrected
   * official-source versions use FrameworkNode.Discussion.
   *
   * Preserve exact-version behavior while presenting the legacy
   * field under its correct user-facing semantic label.
   *
   * Further Discussion is never synthesized from Guidance.
   */
  const usingLegacyGuidanceForDiscussion =
    isControl &&
    !hasText(
      node.discussion,
    ) &&
    hasText(
      node.guidance,
    )

  const controlDiscussion =
    hasText(
      node.discussion,
    )
      ? node.discussion
      : usingLegacyGuidanceForDiscussion
        ? node.guidance
        : node.discussion

  const canonicalControlContentComplete =
    !isControl ||
    (
      hasText(
        controlDiscussion,
      ) &&
      hasText(
        node.furtherDiscussion,
      )
    )

  return (
    <Card
      variant="outlined"
      data-testid={
        variant ===
        'parent-control'
          ? 'framework-objective-parent-control-details'
          : `framework-${node.canonicalType.toLowerCase()}-detail`
      }
      sx={{
        borderColor:
          variant ===
          'parent-control'
            ? 'primary.main'
            : 'divider',
        borderRadius:
          2,
      }}
    >
      <CardContent
        sx={{
          p: {
            xs:
              2,
            md:
              2.5,
          },
        }}
      >
        <Stack
          spacing={2}
          sx={{
            maxWidth:
              1120,
          }}
        >
          {variant ===
            'parent-control' && (
            <Typography
              variant="overline"
              color="primary.main"
              sx={{
                fontWeight:
                  850,
                letterSpacing:
                  0.7,
              }}
            >
              Parent Control Details
            </Typography>
          )}

          <Box>
            <Stack
              direction="row"
              spacing={0.75}
              sx={{
                alignItems:
                  'center',
                flexWrap:
                  'wrap',
              }}
            >
              <Chip
                size="small"
                label={
                  node.displayType ||
                  node.canonicalType
                }
              />

              {node.isAssessable && (
                <Chip
                  size="small"
                  variant="outlined"
                  label="Assessable"
                />
              )}

              {node.isScoreBearing && (
                <Chip
                  size="small"
                  variant="outlined"
                  label="Score Bearing"
                />
              )}

              {isControl &&
                canonicalControlContentComplete && (
                <Chip
                  size="small"
                  variant="outlined"
                  color="success"
                  label="Canonical source complete"
                />
              )}
            </Stack>

            <Typography
              variant="h5"
              sx={{
                mt:
                  1,
                fontWeight:
                  850,
                overflowWrap:
                  'anywhere',
              }}
            >
              {node.code}
            </Typography>

            {!isObjective && (
              <Typography
                variant="body1"
                color="text.secondary"
                sx={{
                  mt:
                    0.5,
                  fontWeight:
                    650,
                  lineHeight:
                    1.55,
                }}
              >
                {node.title}
              </Typography>
            )}

            {isObjective && (
              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.5,
                  fontWeight:
                    700,
                }}
              >
                Assessment Objective
              </Typography>
            )}
          </Box>

          {isControl &&
            !canonicalControlContentComplete && (
            <Alert
              severity="warning"
              variant="outlined"
              data-testid="framework-control-source-incomplete"
            >
              {usingLegacyGuidanceForDiscussion
                ? 'This historical Framework Version stores its Discussion narrative in the legacy Guidance field. Arty is displaying that content as Discussion. Further Discussion remains unavailable until the reconciled official-source Framework Version is selected or activated.'
                : 'This Framework Version does not contain the complete canonical Control source fields. The reconciled official-source Framework Version must be selected or activated before this content is relied upon.'}
            </Alert>
          )}

          <Divider />

          {/*
           * STEP238IEA_CANONICAL_CONTROL_READING_SURFACE
           *
           * Guidance is intentionally excluded from the canonical
           * Control presentation. Legacy CMMC Guidance contained
           * older Discussion material and is not an additional
           * authoritative content section.
           */}
          {isControl && (
            <Stack spacing={1.25}>
              <ContentBlock
                title="Requirement"
                value={
                  node.description ??
                  node.title
                }
                testId="framework-control-requirement"
              />

              <CollapsibleContent
                title="Discussion"
                value={
                  controlDiscussion
                }
                pageLabel={
                  discussionPage
                }
                testId="framework-control-discussion"
                missingMessage="Discussion is unavailable in the selected Framework Version."
                defaultExpanded
              />

              <CollapsibleContent
                title="Further Discussion"
                value={
                  node.furtherDiscussion
                }
                pageLabel={
                  furtherDiscussionPages
                }
                testId="framework-control-further-discussion"
                missingMessage="Further Discussion is unavailable in the selected Framework Version. This indicates that the selected version does not contain the reconciled official-source content."
                defaultExpanded
              />
            </Stack>
          )}

          {isObjective && (
            <ContentBlock
              title="Assessment Objective Statement"
              value={
                objectiveStatement
              }
              testId="framework-objective-statement"
            />
          )}

          {isDomain && (
            <ContentBlock
              title="Domain Description"
              value={
                node.description
              }
              testId="framework-domain-description"
            />
          )}

          {node.scoringRule && (
            <Paper
              variant="outlined"
              sx={{
                p:
                  1.75,
                borderRadius:
                  2,
              }}
            >
              <Stack
                direction={{
                  xs:
                    'column',
                  sm:
                    'row',
                }}
                spacing={1}
                sx={{
                  alignItems: {
                    sm:
                      'center',
                  },
                  justifyContent:
                    'space-between',
                }}
              >
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Scoring Rule
                </Typography>

                <Typography
                  variant="body2"
                  color="text.secondary"
                >
                  Met {node.scoringRule.metDelta}
                  {' | '}
                  Not Met {node.scoringRule.notMetDelta}
                  {' | '}
                  Needs Evidence {node.scoringRule.needsEvidenceDelta}
                  {' | '}
                  N/A {node.scoringRule.notApplicableDelta}
                </Typography>
              </Stack>
            </Paper>
          )}

          <Accordion
            variant="outlined"
            disableGutters
            data-testid="framework-source-provenance"
            sx={{
              borderRadius:
                '8px !important',
              '&:before': {
                display:
                  'none',
              },
            }}
          >
            <AccordionSummary
              expandIcon={
                <ExpandMoreRoundedIcon />
              }
            >
              <Stack
                direction="row"
                spacing={1}
                sx={{
                  alignItems:
                    'center',
                  flexWrap:
                    'wrap',
                }}
              >
                <Typography
                  variant="subtitle2"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Source / Provenance
                </Typography>

                {isObjective &&
                  objectivePage !==
                    null && (
                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        `Page ${objectivePage}`
                      }
                    />
                  )}

                {!isObjective &&
                  sourcePages && (
                    <Chip
                      size="small"
                      variant="outlined"
                      label={
                        `Pages ${sourcePages}`
                      }
                    />
                  )}
              </Stack>
            </AccordionSummary>

            <AccordionDetails>
              <Stack spacing={0.7}>
                <Typography variant="body2">
                  Document:{' '}
                  <strong>
                    {node.sourceDocument ??
                      'Not available'}
                  </strong>
                </Typography>

                <Typography variant="body2">
                  Version:{' '}
                  <strong>
                    {node.sourceVersion ??
                      'Not available'}
                  </strong>
                </Typography>

                <Typography variant="body2">
                  Publication:{' '}
                  <strong>
                    {node.sourcePublication ??
                      'Not available'}
                  </strong>
                </Typography>

                <Typography variant="body2">
                  Reference:{' '}
                  <strong>
                    {node.sourceReference ??
                      node.code}
                  </strong>
                </Typography>

                {isControl &&
                  discussionPage && (
                    <Typography variant="body2">
                      Discussion page:{' '}
                      <strong>
                        {discussionPage}
                      </strong>
                    </Typography>
                  )}

                {isControl &&
                  furtherDiscussionPages && (
                    <Typography variant="body2">
                      Further Discussion pages:{' '}
                      <strong>
                        {furtherDiscussionPages}
                      </strong>
                    </Typography>
                  )}

                {node.sourceUrl && (
                  <Link
                    href={
                      node.sourceUrl
                    }
                    target="_blank"
                    rel="noreferrer"
                    variant="body2"
                  >
                    Open authoritative source
                  </Link>
                )}

                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{
                    pt:
                      0.5,
                    overflowWrap:
                      'anywhere',
                  }}
                >
                  Logical Node ID:{' '}
                  {node.logicalNodeId}
                </Typography>
              </Stack>
            </AccordionDetails>
          </Accordion>
        </Stack>
      </CardContent>
    </Card>
  )
}