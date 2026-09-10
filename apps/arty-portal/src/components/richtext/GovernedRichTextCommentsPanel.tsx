import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  GovernedRichTextCommentContext,
  GovernedRichTextCommentResult,
  GovernedRichTextCommentThreadResult,
} from '../../services/api/governedRichTextComments'

type Props = {
  context:
    GovernedRichTextCommentContext

  threads:
    GovernedRichTextCommentThreadResult[]

  selectedThread:
    GovernedRichTextCommentThreadResult | null

  selectedThreadId:
    string | null

  panelOpen: boolean
  loading: boolean
  busy: boolean

  error:
    string | null

  replyBody: string

  createOpen: boolean
  createBody: string

  selectedAnchorText:
    string | null

  maximumCommentBodyLength: number

  onTogglePanel: () => void

  onSelectThread: (
    threadId: string,
  ) => void

  onRefresh: () => void

  onReplyBodyChange: (
    value: string,
  ) => void

  onSubmitReply: () =>
    void |
    Promise<void>

  onChangeStatus: () =>
    void |
    Promise<void>

  onCreateBodyChange: (
    value: string,
  ) => void

  onCloseCreate: () => void

  onSubmitCreate: () =>
    void |
    Promise<void>
}

function shortIdentifier(
  value: string,
) {
  return value.length >
    8
    ? value.slice(
        0,
        8,
      )
    : value
}

function actorLabel(
  comment:
    GovernedRichTextCommentResult,
) {
  const designation =
    comment.designation
      ?.trim()

  const accessPath =
    comment.accessPath
      ?.trim()

  return `${
    designation ||
    accessPath ||
    'User'
  } · ${shortIdentifier(
    comment.createdByUserId,
  )}`
}

function formatTimestamp(
  value: string,
) {
  const parsed =
    new Date(
      value,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    )
  ) {
    return value
  }

  return parsed.toLocaleString()
}

export default function GovernedRichTextCommentsPanel({
  context,
  threads,
  selectedThread,
  selectedThreadId,
  panelOpen,
  loading,
  busy,
  error,
  replyBody,
  createOpen,
  createBody,
  selectedAnchorText,
  maximumCommentBodyLength,
  onTogglePanel,
  onSelectThread,
  onRefresh,
  onReplyBodyChange,
  onSubmitReply,
  onChangeStatus,
  onCreateBodyChange,
  onCloseCreate,
  onSubmitCreate,
}: Props) {
  const openThreadCount =
    threads.filter(
      thread =>
        thread.status ===
        'Open',
    ).length

  return (
    <>
      <Paper
        variant="outlined"
        square
        sx={{
          borderLeft:
            0,
          borderRight:
            0,
          borderBottom:
            0,
        }}
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            minHeight:
              46,
            px:
              1.5,
            py:
              0.75,
            alignItems:
              'center',
            justifyContent:
              'space-between',
            flexWrap:
              'wrap',
            gap:
              1,
          }}
        >
          <Button
            size="small"
            onClick={
              onTogglePanel
            }
            aria-expanded={
              panelOpen
            }
            sx={{
              textTransform:
                'none',
              fontWeight:
                750,
            }}
          >
            {
              `Comments (${threads.length})`
            }
          </Button>

          <Stack
            direction="row"
            spacing={0.75}
            sx={{
              alignItems:
                'center',
            }}
          >
            <Chip
              size="small"
              variant="outlined"
              label={`${openThreadCount} open`}
            />

            {loading && (
              <CircularProgress
                size={18}
                aria-label="Loading governed comments"
              />
            )}
          </Stack>
        </Stack>

        {panelOpen && (
          <>
            <Divider />

            <Box
              sx={{
                p:
                  1.5,
              }}
            >
              <Stack
                spacing={1.5}
              >
                {error && (
                  <Alert
                    severity="warning"
                    action={
                      <Button
                        color="inherit"
                        size="small"
                        onClick={
                          onRefresh
                        }
                      >
                        Refresh
                      </Button>
                    }
                  >
                    {error}
                  </Alert>
                )}

                {!loading &&
                threads.length ===
                  0 ? (
                  <Typography
                    variant="body2"
                    color="text.secondary"
                  >
                    No comment threads exist for this governed field.
                  </Typography>
                ) : (
                  <Box
                    sx={{
                      display:
                        'grid',
                      gridTemplateColumns: {
                        xs:
                          '1fr',
                        md:
                          'minmax(220px,0.7fr) minmax(0,1.3fr)',
                      },
                      gap:
                        1.5,
                    }}
                  >
                    <Stack
                      spacing={0.75}
                      sx={{
                        maxHeight:
                          420,
                        overflowY:
                          'auto',
                      }}
                    >
                      {threads.map(
                        thread => (
                          <Button
                            key={
                              thread.threadId
                            }
                            variant={
                              selectedThreadId ===
                              thread.threadId
                                ? 'contained'
                                : 'outlined'
                            }
                            onClick={() =>
                              onSelectThread(
                                thread.threadId,
                              )
                            }
                            sx={{
                              display:
                                'block',
                              width:
                                '100%',
                              p:
                                1,
                              textAlign:
                                'left',
                              textTransform:
                                'none',
                            }}
                          >
                            <Stack
                              spacing={0.5}
                            >
                              <Stack
                                direction="row"
                                spacing={0.75}
                                sx={{
                                  alignItems:
                                    'center',
                                  justifyContent:
                                    'space-between',
                                }}
                              >
                                <Typography
                                  variant="caption"
                                  sx={{
                                    fontWeight:
                                      800,
                                  }}
                                >
                                  {
                                    thread.status
                                  }
                                </Typography>

                                <Typography
                                  variant="caption"
                                >
                                  {
                                    `${thread.comments.length} message${
                                      thread.comments.length ===
                                      1
                                        ? ''
                                        : 's'
                                    }`
                                  }
                                </Typography>
                              </Stack>

                              <Typography
                                variant="body2"
                                sx={{
                                  overflow:
                                    'hidden',
                                  display:
                                    '-webkit-box',
                                  WebkitLineClamp:
                                    2,
                                  WebkitBoxOrient:
                                    'vertical',
                                  overflowWrap:
                                    'anywhere',
                                }}
                              >
                                {
                                  thread
                                    .anchorTextSnapshot
                                }
                              </Typography>
                            </Stack>
                          </Button>
                        ),
                      )}
                    </Stack>

                    <Box
                      sx={{
                        minWidth:
                          0,
                      }}
                    >
                      {selectedThread ? (
                        <Stack
                          spacing={1.25}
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
                              justifyContent:
                                'space-between',
                              alignItems: {
                                sm:
                                  'center',
                              },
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
                              >
                                Anchored text
                              </Typography>

                              <Typography
                                variant="body2"
                                sx={{
                                  mt:
                                    0.3,
                                  fontWeight:
                                    700,
                                  overflowWrap:
                                    'anywhere',
                                }}
                              >
                                {
                                  selectedThread
                                    .anchorTextSnapshot
                                }
                              </Typography>
                            </Box>

                            {context.canCollaborate && (
                              <Button
                                size="small"
                                variant="outlined"
                                disabled={
                                  busy
                                }
                                onClick={() =>
                                  void onChangeStatus()
                                }
                              >
                                {
                                  selectedThread.status ===
                                  'Open'
                                    ? 'Resolve'
                                    : 'Reopen'
                                }
                              </Button>
                            )}
                          </Stack>

                          <Divider />

                          <Stack
                            spacing={1}
                            sx={{
                              maxHeight:
                                320,
                              overflowY:
                                'auto',
                            }}
                          >
                            {selectedThread.comments.map(
                              comment => (
                                <Paper
                                  key={
                                    comment.commentId
                                  }
                                  variant="outlined"
                                  sx={{
                                    p:
                                      1.25,
                                  }}
                                >
                                  <Stack
                                    spacing={0.6}
                                  >
                                    <Stack
                                      direction="row"
                                      spacing={1}
                                      sx={{
                                        alignItems:
                                          'center',
                                        justifyContent:
                                          'space-between',
                                        flexWrap:
                                          'wrap',
                                        gap:
                                          0.5,
                                      }}
                                    >
                                      <Typography
                                        variant="caption"
                                        sx={{
                                          fontWeight:
                                            800,
                                        }}
                                      >
                                        {
                                          actorLabel(
                                            comment,
                                          )
                                        }
                                      </Typography>

                                      <Typography
                                        variant="caption"
                                        color="text.secondary"
                                      >
                                        {
                                          formatTimestamp(
                                            comment.createdAtUtc,
                                          )
                                        }
                                      </Typography>
                                    </Stack>

                                    <Typography
                                      variant="body2"
                                      sx={{
                                        whiteSpace:
                                          'pre-wrap',
                                        overflowWrap:
                                          'anywhere',
                                      }}
                                    >
                                      {
                                        comment.body
                                      }
                                    </Typography>
                                  </Stack>
                                </Paper>
                              ),
                            )}
                          </Stack>

                          {context.canCollaborate &&
                          selectedThread.status ===
                            'Open' && (
                            <>
                              <Divider />

                              <TextField
                                fullWidth
                                multiline
                                minRows={3}
                                maxRows={8}
                                label="Reply"
                                value={
                                  replyBody
                                }
                                disabled={
                                  busy
                                }
                                onChange={
                                  event =>
                                    onReplyBodyChange(
                                      event.target
                                        .value,
                                    )
                                }
                                slotProps={{
                                  htmlInput: {
                                    maxLength:
                                      maximumCommentBodyLength,
                                  },
                                }}
                                helperText={
                                  `${replyBody.trim().length}/${maximumCommentBodyLength}`
                                }
                              />

                              <Button
                                variant="contained"
                                disabled={
                                  busy ||
                                  !replyBody
                                    .trim()
                                }
                                onClick={() =>
                                  void onSubmitReply()
                                }
                                sx={{
                                  alignSelf:
                                    'flex-start',
                                }}
                              >
                                Add Reply
                              </Button>
                            </>
                          )}
                        </Stack>
                      ) : (
                        <Typography
                          variant="body2"
                          color="text.secondary"
                        >
                          Select a comment thread to view its discussion.
                        </Typography>
                      )}
                    </Box>
                  </Box>
                )}
              </Stack>
            </Box>
          </>
        )}
      </Paper>

      <Dialog
        open={
          createOpen
        }
        onClose={
          onCloseCreate
        }
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Add Governed Comment
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={1.5}
            sx={{
              pt:
                1,
            }}
          >
            {selectedAnchorText && (
              <Alert
                severity="info"
                variant="outlined"
              >
                {
                  `Commenting on: “${selectedAnchorText}”`
                }
              </Alert>
            )}

            {error && (
              <Alert
                severity="warning"
              >
                {error}
              </Alert>
            )}

            <TextField
              autoFocus
              fullWidth
              multiline
              minRows={4}
              maxRows={10}
              label="Comment"
              value={
                createBody
              }
              disabled={
                busy
              }
              onChange={
                event =>
                  onCreateBodyChange(
                    event.target
                      .value,
                  )
              }
              slotProps={{
                htmlInput: {
                  maxLength:
                    maximumCommentBodyLength,
                },
              }}
              helperText={
                `${createBody.trim().length}/${maximumCommentBodyLength}`
              }
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              busy
            }
            onClick={
              onCloseCreate
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !createBody
                .trim()
            }
            onClick={() =>
              void onSubmitCreate()
            }
          >
            Add Comment
          </Button>
        </DialogActions>
      </Dialog>
    </>
  )
}
