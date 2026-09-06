import {
  Alert,
  Box,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactObjectiveMapping,
} from '../../../../services/api/organizationArtifacts'

type Props = {
  count: number
  mappings:
    readonly OrganizationArtifactObjectiveMapping[]
}

export default function ArtifactControlMappingsShell(
  props: Props,
) {
  return (
    <Card variant="outlined">
      <CardContent>
        <Stack spacing={2}>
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
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    800,
                }}
              >
                Control Mappings
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.35,
                }}
              >
                Canonical Artifact-to-Objective relationships captured against exact Framework and Objective identities.
              </Typography>
            </Box>

            <Chip
              variant="outlined"
              label={
                `${props.count} mapped`
              }
            />
          </Stack>

          {props.mappings.length ===
            0 ? (
            <Alert severity="info">
              This Artifact does not have any Objective mappings.
            </Alert>
          ) : (
            <Stack spacing={1}>
              {props.mappings.map(
                mapping => (
                  <Box
                    key={
                      mapping.mappingId
                    }
                    sx={{
                      p:
                        1.5,
                      border:
                        1,
                      borderColor:
                        'divider',
                      borderRadius:
                        1.5,
                    }}
                  >
                    <Stack spacing={0.75}>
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
                          variant="body2"
                          sx={{
                            fontWeight:
                              800,
                          }}
                        >
                          {
                            mapping.objectiveCode
                          } — {
                            mapping.objectiveTitle
                          }
                        </Typography>

                        {mapping.domainTitle && (
                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              mapping.domainTitle
                            }
                          />
                        )}
                      </Stack>

                      {(mapping.controlCode ||
                        mapping.controlTitle) && (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          {
                            [
                              mapping.controlCode,
                              mapping.controlTitle,
                            ]
                              .filter(Boolean)
                              .join(' — ')
                          }
                        </Typography>
                      )}

                      {mapping.mappingRationale ? (
                        <Typography
                          variant="body2"
                          sx={{
                            mt:
                              0.5,
                            lineHeight:
                              1.6,
                            whiteSpace:
                              'pre-wrap',
                          }}
                        >
                          {
                            mapping.mappingRationale
                          }
                        </Typography>
                      ) : (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                        >
                          No mapping rationale has been provided.
                        </Typography>
                      )}
                    </Stack>
                  </Box>
                ),
              )}
            </Stack>
          )}
        </Stack>
      </CardContent>
    </Card>
  )
}
