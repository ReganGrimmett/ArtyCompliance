import {
  Alert,
  Box,
  Chip,
  CircularProgress,
  Dialog,
  DialogContent,
  DialogTitle,
  List,
  ListItemButton,
  ListItemText,
  Stack,
  Tab,
  Tabs,
  TextField,
  Typography,
} from '@mui/material'

import {
  useEffect,
  useMemo,
  useState,
} from 'react'

import type {
  GovernedRichTextReferenceContext,
  GovernedRichTextReferenceTarget,
  GovernedRichTextReferenceTargetType,
} from './GovernedRichTextReferenceExtension'

export type GovernedRichTextReferencePickerMode =
  | 'mention'
  | 'internalLink'

type Category = {
  key: string
  label: string
  targetTypes?:
    readonly GovernedRichTextReferenceTargetType[]
}

const categories:
  readonly Category[] = [
    {
      key:
        'all',
      label:
        'All',
    },
    {
      key:
        'documents',
      label:
        'Documents',
      targetTypes: [
        'Document',
        'DocumentSection',
      ],
    },
    {
      key:
        'artifacts',
      label:
        'Artifacts',
      targetTypes: [
        'Artifact',
        'ArtifactVersion',
        'Evidence',
      ],
    },
    {
      key:
        'requirements',
      label:
        'Requirements',
      targetTypes: [
        'FrameworkRequirement',
      ],
    },
    {
      key:
        'objectives',
      label:
        'Objectives',
      targetTypes: [
        'Objective',
      ],
    },
    {
      key:
        'assessments',
      label:
        'Assessments',
      targetTypes: [
        'Assessment',
      ],
    },
    {
      key:
        'findings',
      label:
        'Findings',
      targetTypes: [
        'Finding',
        'Poam',
      ],
    },
    {
      key:
        'tasks',
      label:
        'Tasks',
      targetTypes: [
        'Task',
      ],
    },
  ]

type Props = {
  open: boolean

  mode:
    GovernedRichTextReferencePickerMode

  context:
    GovernedRichTextReferenceContext

  selectedText?: string

  onClose: () => void

  onSelect: (
    target:
      GovernedRichTextReferenceTarget,
  ) => void
}

export default function GovernedRichTextReferencePicker(
  props: Props,
) {
  const [
    category,
    setCategory,
  ] =
    useState(
      'all',
    )

  const [
    query,
    setQuery,
  ] =
    useState(
      '',
    )

  const [
    results,
    setResults,
  ] =
    useState<
      GovernedRichTextReferenceTarget[]
    >(
      [],
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<
      string |
      null
    >(
      null,
    )

  const activeCategory =
    useMemo(
      () =>
        categories.find(
          item =>
            item.key ===
            category,
        ) ??
        categories[0]!,
      [
        category,
      ],
    )

  useEffect(
    () => {
      if (!props.open) {
        return
      }

      const controller =
        new AbortController()

      const timer =
        globalThis.setTimeout(
          () => {
            if (
              controller
                .signal
                .aborted
            ) {
              return
            }

            setLoading(
              true,
            )

            setError(
              null,
            )

            const trimmed =
              query.trim()

            const useRecent =
              !trimmed &&
              !activeCategory
                .targetTypes &&
              Boolean(
                props.context
                  .recentTargets,
              )

            const operation =
              useRecent
                ? props.context
                    .recentTargets!(
                      controller.signal,
                    )
                : props.context
                    .searchTargets(
                      {
                        query:
                          trimmed,
                        targetTypes:
                          activeCategory
                            .targetTypes,
                        currentAssessmentId:
                          props.context
                            .currentAssessmentId ??
                          null,
                        limit:
                          30,
                      },
                      controller.signal,
                    )

            void operation
              .then(
                values => {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setResults(
                      values,
                    )
                  }
                },
              )
              .catch(
                caught => {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setResults(
                      [],
                    )

                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to search authorized Arty references.',
                    )
                  }
                },
              )
              .finally(
                () => {
                  if (
                    !controller
                      .signal
                      .aborted
                  ) {
                    setLoading(
                      false,
                    )
                  }
                },
              )
          },
          250,
        )

      return () => {
        globalThis.clearTimeout(
          timer,
        )

        controller.abort()
      }
    },
    [
      activeCategory
        .targetTypes,
      props.context,
      props.open,
      query,
    ],
  )

  return (
    <Dialog
      open={
        props.open
      }
      onClose={
        props.onClose
      }
      fullWidth
      maxWidth="md"
    >
      <DialogTitle>
        {props.mode ===
          'mention'
          ? '@ Reference'
          : 'Link to Arty Object'}
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={2}
          sx={{
            pt:
              0.5,
          }}
        >
          {props.mode ===
            'internalLink' &&
            props.selectedText
              ?.trim() && (
              <Alert
                severity="info"
                variant="outlined"
              >
                {
                  `Selected text: ${props.selectedText.trim()}`
                }
              </Alert>
            )}

          <TextField
            autoFocus
            label="Search Arty"
            placeholder="Search authorized Documents, Artifacts, Assessments, Requirements, Findings, Tasks..."
            value={
              query
            }
            onChange={
              event =>
                setQuery(
                  event.target.value,
                )
            }
            fullWidth
          />

          <Tabs
            value={
              category
            }
            onChange={(
              _event,
              value:
                string,
            ) =>
              setCategory(
                value,
              )
            }
            variant="scrollable"
            scrollButtons="auto"
            aria-label="Arty reference categories"
          >
            {categories.map(
              item => (
                <Tab
                  key={
                    item.key
                  }
                  value={
                    item.key
                  }
                  label={
                    item.label
                  }
                />
              ),
            )}
          </Tabs>

          {error && (
            <Alert
              severity="error"
            >
              {error}
            </Alert>
          )}

          {loading ? (
            <Stack
              direction="row"
              spacing={1}
              sx={{
                py:
                  4,
                alignItems:
                  'center',
                justifyContent:
                  'center',
              }}
            >
              <CircularProgress
                size={22}
              />

              <Typography
                color="text.secondary"
              >
                Searching authorized Arty objects...
              </Typography>
            </Stack>
          ) : results.length ===
              0 ? (
            <Typography
              color="text.secondary"
              sx={{
                py:
                  3,
                textAlign:
                  'center',
              }}
            >
              No authorized matching objects were found.
            </Typography>
          ) : (
            <List
              disablePadding
              sx={{
                maxHeight:
                  440,
                overflowY:
                  'auto',
                border:
                  1,
                borderColor:
                  'divider',
                borderRadius:
                  1,
              }}
            >
              {results.map(
                target => (
                  <ListItemButton
                    key={
                      [
                        target
                          .targetObjectType,
                        target
                          .targetObjectId,
                        target
                          .targetVersionId ??
                          '',
                        target
                          .targetSectionId ??
                          '',
                      ].join(
                        ':',
                      )
                    }
                    onClick={() =>
                      props.onSelect(
                        target,
                      )
                    }
                  >
                    <ListItemText
                      primary={
                        target.displayLabel
                      }
                      secondary={
                        target.secondaryLabel ??
                        target.targetSectionId ??
                        undefined
                      }
                    />

                    <Box
                      sx={{
                        ml:
                          1,
                      }}
                    >
                      <Chip
                        size="small"
                        variant="outlined"
                        label={
                          target.targetObjectType
                        }
                      />
                    </Box>
                  </ListItemButton>
                ),
              )}
            </List>
          )}
        </Stack>
      </DialogContent>
    </Dialog>
  )
}
