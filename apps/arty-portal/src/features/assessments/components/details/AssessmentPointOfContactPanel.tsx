import {
  useCallback,
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Autocomplete,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Radio,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import AddRoundedIcon from '@mui/icons-material/AddRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'

import {
  createOrganizationContact,
  getAssessmentPointsOfContact,
  listAssessmentPointOfContactUsers,
  listOrganizationContacts,
  replaceAssessmentPointsOfContact,
} from '../../../../services/api/assessmentPointsOfContact'

import type {
  AssessmentPointOfContactUserOption,
  AssessmentPointOfContactWorkspaceResult,
  OrganizationContactResult,
} from '../../../../services/api/assessmentPointsOfContact'

import {
  buildReplaceAssessmentPointsOfContactRequest,
  createArtyUserContactOption,
  createAssessmentPointOfContactDrafts,
  createOrganizationContactForm,
  createStoredContactOption,
  mergeAssessmentContactOptions,
  normalizeOrganizationContactForm,
  replaceDraftSelection,
  setPrimaryAssessmentContact,
} from '../../models/assessmentPointOfContactModel'

import type {
  AssessmentPointOfContactDraft,
  AssessmentPointOfContactOption,
  OrganizationContactForm,
} from '../../models/assessmentPointOfContactModel'

type Props = {
  organizationId: string
  assessmentId: string
  canManage: boolean
  isFinalized: boolean
  onChanged: () => void | Promise<void>
}

function getErrorMessage(
  caught: unknown,
) {
  if (
    typeof caught === 'object' &&
    caught !== null &&
    'response' in caught
  ) {
    const response =
      (
        caught as {
          response?: {
            data?: {
              detail?: string
              error?: string
              title?: string
            }
          }
        }
      ).response

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'The contact operation failed.'
    )
  }

  return caught instanceof Error
    ? caught.message
    : 'The contact operation failed.'
}

function secondaryText(
  contact: AssessmentPointOfContactDraft,
) {
  return [
    contact.title,
    contact.email,
    contact.phone,
  ]
    .filter(Boolean)
    .join(' · ')
}

export default function AssessmentPointOfContactPanel({
  organizationId,
  assessmentId,
  canManage,
  isFinalized,
  onChanged,
}: Props) {
  const editable =
    canManage &&
    !isFinalized

  const [
    workspace,
    setWorkspace,
  ] =
    useState<AssessmentPointOfContactWorkspaceResult | null>(
      null,
    )

  const [
    users,
    setUsers,
  ] =
    useState<AssessmentPointOfContactUserOption[]>(
      [],
    )

  const [
    storedContacts,
    setStoredContacts,
  ] =
    useState<OrganizationContactResult[]>(
      [],
    )

  const [
    drafts,
    setDrafts,
  ] =
    useState<AssessmentPointOfContactDraft[]>(
      [],
    )

  const [
    loading,
    setLoading,
  ] =
    useState(
      true,
    )

  const [
    busy,
    setBusy,
  ] =
    useState(
      false,
    )

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    addOpen,
    setAddOpen,
  ] =
    useState(
      false,
    )

  const [
    contactForm,
    setContactForm,
  ] =
    useState<OrganizationContactForm>(
      createOrganizationContactForm(),
    )

  const load =
    useCallback(
      async () => {
        setLoading(
          true,
        )

        setError(
          null,
        )

        try {
          const [
            workspaceResult,
            storedResult,
          ] =
            await Promise.all([
              getAssessmentPointsOfContact(
                organizationId,
                assessmentId,
              ),

              listOrganizationContacts(
                organizationId,
                assessmentId,
              ),
            ])

          const userResult =
            editable
              ? await listAssessmentPointOfContactUsers(
                  organizationId,
                  assessmentId,
                )
              : []

          setWorkspace(
            workspaceResult,
          )

          setStoredContacts(
            storedResult,
          )

          setUsers(
            userResult,
          )

          setDrafts(
            createAssessmentPointOfContactDrafts(
              workspaceResult,
            ),
          )
        }
        catch (caught) {
          setError(
            getErrorMessage(
              caught,
            ),
          )
        }
        finally {
          setLoading(
            false,
          )
        }
      },
      [
        assessmentId,
        editable,
        organizationId,
      ],
    )

  useEffect(
    () => {
      const timer =
        window.setTimeout(
          () => {
            void load()
          },
          0,
        )

      return () =>
        window.clearTimeout(
          timer,
        )
    },
    [
      load,
    ],
  )

  const options =
    mergeAssessmentContactOptions([
      ...users.map(
        createArtyUserContactOption,
      ),

      ...storedContacts.map(
        createStoredContactOption,
      ),

      ...drafts.map(
        draft => ({
          key:
            draft.key,
          source:
            draft.source,
          artyUserId:
            draft.artyUserId,
          organizationContactId:
            draft.organizationContactId,
          displayName:
            draft.displayName,
          email:
            draft.email,
          phone:
            draft.phone,
          title:
            draft.title,
        }),
      ),
    ])

  const selectedOptions =
    drafts.map(
      draft =>
        options.find(
          option =>
            option.key ===
            draft.key,
        ) ?? {
          key:
            draft.key,
          source:
            draft.source,
          artyUserId:
            draft.artyUserId,
          organizationContactId:
            draft.organizationContactId,
          displayName:
            draft.displayName,
          email:
            draft.email,
          phone:
            draft.phone,
          title:
            draft.title,
        },
    )

  async function saveContacts() {
    if (
      !editable ||
      !workspace
    ) {
      return
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    try {
      const updated =
        await replaceAssessmentPointsOfContact(
          organizationId,
          assessmentId,
          buildReplaceAssessmentPointsOfContactRequest(
            workspace,
            drafts,
          ),
        )

      setWorkspace(
        updated,
      )

      setDrafts(
        createAssessmentPointOfContactDrafts(
          updated,
        ),
      )

      await onChanged()
    }
    catch (caught) {
      setError(
        getErrorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(
        false,
      )
    }
  }

  async function addContact() {
    if (!editable) {
      return
    }

    setBusy(
      true,
    )

    setError(
      null,
    )

    try {
      const created =
        await createOrganizationContact(
          organizationId,
          assessmentId,
          normalizeOrganizationContactForm(
            contactForm,
          ),
        )

      setStoredContacts(
        current => [
          ...current,
          created,
        ],
      )

      const option =
        createStoredContactOption(
          created,
        )

      setDrafts(
        current =>
          replaceDraftSelection(
            current,
            [
              ...current,
              option,
            ],
          ),
      )

      setContactForm(
        createOrganizationContactForm(),
      )

      setAddOpen(
        false,
      )
    }
    catch (caught) {
      setError(
        getErrorMessage(
          caught,
        ),
      )
    }
    finally {
      setBusy(
        false,
      )
    }
  }

  return (
    <Card
      variant="outlined"
      data-testid="assessment-poc-panel"
    >
      <CardContent>
        <Stack
          spacing={2}
        >
          <Stack
            direction={{
              xs:
                'column',
              md:
                'row',
            }}
            spacing={1.5}
            sx={{
              justifyContent:
                'space-between',
              alignItems: {
                xs:
                  'stretch',
                md:
                  'center',
              },
            }}
          >
            <Box>
              <Typography
                variant="h6"
                sx={{
                  fontWeight:
                    700,
                }}
              >
                Organization Points of Contact
              </Typography>

              <Typography
                variant="body2"
                color="text.secondary"
                sx={{
                  mt:
                    0.4,
                }}
              >
                Assign one or more Organization contacts to this Assessment.
              </Typography>
            </Box>

            <Stack
              direction="row"
              spacing={1}
              sx={{
                flexWrap:
                  'wrap',
              }}
            >
              <Button
                size="small"
                startIcon={
                  <RefreshRoundedIcon />
                }
                disabled={
                  loading ||
                  busy
                }
                onClick={() =>
                  void load()
                }
              >
                Refresh
              </Button>

              {editable && (
                <Button
                  size="small"
                  variant="outlined"
                  startIcon={
                    <AddRoundedIcon />
                  }
                  disabled={
                    busy
                  }
                  onClick={() =>
                    setAddOpen(
                      true,
                    )
                  }
                >
                  Add Contact
                </Button>
              )}

              {editable && (
                <Button
                  size="small"
                  variant="contained"
                  startIcon={
                    <SaveRoundedIcon />
                  }
                  disabled={
                    busy ||
                    loading ||
                    !workspace
                  }
                  onClick={() =>
                    void saveContacts()
                  }
                >
                  Save Contacts
                </Button>
              )}
            </Stack>
          </Stack>

          {isFinalized && (
            <Alert severity="info">
              Finalized assessments preserve their contact assignments as historical configuration.
            </Alert>
          )}

          {error && (
            <Alert
              severity="error"
              onClose={() =>
                setError(
                  null,
                )
              }
            >
              {error}
            </Alert>
          )}

          {loading ? (
            <Box
              sx={{
                display:
                  'flex',
                justifyContent:
                  'center',
                py:
                  3,
              }}
            >
              <CircularProgress
                size={28}
              />
            </Box>
          ) : (
            <>
              {editable && (
                <Autocomplete
                  multiple
                  disableCloseOnSelect
                  filterSelectedOptions
                  options={
                    options
                  }
                  value={
                    selectedOptions
                  }
                  isOptionEqualToValue={(
                    option,
                    value,
                  ) =>
                    option.key ===
                    value.key
                  }
                  getOptionLabel={
                    option =>
                      option.displayName
                  }
                  onChange={(
                    _,
                    next,
                  ) =>
                    setDrafts(
                      current =>
                        replaceDraftSelection(
                          current,
                          next as AssessmentPointOfContactOption[],
                        ),
                    )
                  }

                  renderInput={
                    params => (
                      <TextField
                        {...params}
                        label="Assessment Points of Contact"
                        placeholder="Search contacts"
                        helperText="Select contacts, then choose the Primary contact below."
                      />
                    )
                  }
                />
              )}

              {drafts.length === 0 ? (
                <Alert severity="info">
                  No Organization Points of Contact are assigned.
                </Alert>
              ) : (
                <Stack spacing={1}>
                  {drafts.map(
                    contact => (
                      <Box
                        key={
                          contact.key
                        }
                        sx={{
                          display:
                            'grid',
                          gridTemplateColumns:
                            'auto minmax(0, 1fr)',
                          gap:
                            1,
                          alignItems:
                            'center',
                          p:
                            1.25,
                          border:
                            '1px solid',
                          borderColor:
                            contact.isPrimary
                              ? 'primary.main'
                              : 'divider',
                          borderRadius:
                            2,
                        }}
                      >
                        <Radio
                          checked={
                            contact.isPrimary
                          }
                          disabled={
                            !editable
                          }
                          onChange={() =>
                            setDrafts(
                              current =>
                                setPrimaryAssessmentContact(
                                  current,
                                  contact.key,
                                ),
                            )
                          }
                          slotProps={{
                            input: {
                              'aria-label':
                                `Set ${contact.displayName} as primary contact`,
                            },
                          }}
                        />

                        <Box
                          sx={{
                            minWidth:
                              0,
                          }}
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
                              variant="body2"
                              sx={{
                                fontWeight:
                                  700,
                              }}
                            >
                              {contact.displayName}
                            </Typography>

                            {contact.isPrimary && (
                              <Chip
                                label="Primary"
                                size="small"
                                color="primary"
                              />
                            )}

                            <Chip
                              label={
                                contact.source ===
                                'ArtyUser'
                                  ? 'Arty User'
                                  : 'Stored Contact'
                              }
                              size="small"
                              variant="outlined"
                            />
                          </Stack>

                          {secondaryText(
                            contact,
                          ) && (
                            <Typography
                              variant="caption"
                              color="text.secondary"
                            >
                              {secondaryText(
                                contact,
                              )}
                            </Typography>
                          )}
                        </Box>
                      </Box>
                    ),
                  )}
                </Stack>
              )}
            </>
          )}
        </Stack>
      </CardContent>

      <Dialog
        open={
          addOpen
        }
        onClose={() => {
          if (!busy) {
            setAddOpen(
              false,
            )
          }
        }}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>
          Add Organization Contact
        </DialogTitle>

        <DialogContent>
          <Stack
            spacing={2}
            sx={{
              pt:
                1,
            }}
          >
            <Alert severity="info">
              A stored contact does not create an Arty account or grant system access.
            </Alert>

            <TextField
              autoFocus
              label="Contact Name"
              value={
                contactForm.displayName
              }
              onChange={
                event =>
                  setContactForm(
                    current => ({
                      ...current,
                      displayName:
                        event.target.value,
                    }),
                  )
              }
            />

            <TextField
              label="Title"
              value={
                contactForm.title
              }
              onChange={
                event =>
                  setContactForm(
                    current => ({
                      ...current,
                      title:
                        event.target.value,
                    }),
                  )
              }
            />

            <TextField
              label="Email"
              type="email"
              value={
                contactForm.email
              }
              onChange={
                event =>
                  setContactForm(
                    current => ({
                      ...current,
                      email:
                        event.target.value,
                    }),
                  )
              }
            />

            <TextField
              label="Phone"
              value={
                contactForm.phone
              }
              onChange={
                event =>
                  setContactForm(
                    current => ({
                      ...current,
                      phone:
                        event.target.value,
                    }),
                  )
              }
            />
          </Stack>
        </DialogContent>

        <DialogActions>
          <Button
            disabled={
              busy
            }
            onClick={() =>
              setAddOpen(
                false,
              )
            }
          >
            Cancel
          </Button>

          <Button
            variant="contained"
            disabled={
              busy ||
              !contactForm
                .displayName
                .trim()
            }
            onClick={() =>
              void addContact()
            }
          >
            Add Contact
          </Button>
        </DialogActions>
      </Dialog>
    </Card>
  )
}