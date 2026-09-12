import {
  useRef,
  useState,
} from 'react'

import {
  Alert,
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Stack,
  Typography,
} from '@mui/material'

import DownloadRoundedIcon from '@mui/icons-material/DownloadRounded'
import UploadFileRoundedIcon from '@mui/icons-material/UploadFileRounded'

import {
  importFramework,
  type FrameworkDetail,
  type FrameworkImportRequest,
} from '../../../../services/api/frameworks'

import {
  frameworkImportTemplate,
  readFrameworkImportFile,
} from './FrameworkLibraryImportModel'

type Props = {
  open: boolean
  organizationId: string
  onClose: () => void
  onImported:
    (framework: FrameworkDetail) => void
}

function errorMessage(
  caught: unknown,
) {
  if (
    typeof caught ===
      'object' &&
    caught !==
      null &&
    'response' in
      caught
  ) {
    const response =
      (
        caught as {
          response?: {
            data?: {
              error?: string
              detail?: string
              title?: string
              errors?: string[]
            }
          }
        }
      ).response

    if (
      response?.data
        ?.errors
        ?.length
    ) {
      return response.data.errors.join(
        ' ',
      )
    }

    return (
      response?.data?.error ??
      response?.data?.detail ??
      response?.data?.title ??
      'Framework import failed.'
    )
  }

  if (
    caught instanceof
    Error
  ) {
    return caught.message
  }

  return 'Framework import failed.'
}

export default function FrameworkLibraryImportDialog({
  open,
  organizationId,
  onClose,
  onImported,
}: Props) {
  const inputRef =
    useRef<HTMLInputElement | null>(
      null,
    )

  const [
    fileName,
    setFileName,
  ] =
    useState<string | null>(
      null,
    )

  const [
    request,
    setRequest,
  ] =
    useState<
      FrameworkImportRequest |
      null
    >(
      null,
    )

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  const [
    busy,
    setBusy,
  ] =
    useState(false)

  function reset() {
    setFileName(
      null,
    )

    setRequest(
      null,
    )

    setError(
      null,
    )
  }

  function close() {
    if (busy) {
      return
    }

    reset()
    onClose()
  }

  async function selectFile(
    file: File | null,
  ) {
    setError(
      null,
    )

    setRequest(
      null,
    )

    setFileName(
      file?.name ??
      null,
    )

    if (!file) {
      return
    }

    try {
      const parsed =
        await readFrameworkImportFile(
          file,
        )

      setRequest(
        parsed,
      )
    }
    catch (caught) {
      setError(
        errorMessage(
          caught,
        ),
      )
    }
  }

  async function executeImport() {
    if (
      !organizationId ||
      !request ||
      busy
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
      const imported =
        await importFramework(
          organizationId,
          request,
        )

      reset()

      onImported(
        imported,
      )
    }
    catch (caught) {
      setError(
        errorMessage(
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

  function downloadTemplate() {
    const blob =
      new Blob(
        [
          JSON.stringify(
            frameworkImportTemplate,
            null,
            2,
          ),
        ],
        {
          type:
            'application/json',
        },
      )

    const url =
      URL.createObjectURL(
        blob,
      )

    const anchor =
      document.createElement(
        'a',
      )

    anchor.href =
      url

    anchor.download =
      'arty-framework-import-template.json'

    anchor.click()

    URL.revokeObjectURL(
      url,
    )
  }

  return (
    <Dialog
      open={open}
      onClose={close}
      fullWidth
      maxWidth="md"
      data-testid="framework-import-dialog"
    >
      <DialogTitle>
        Import Framework
      </DialogTitle>

      <DialogContent>
        <Stack
          spacing={2}
          sx={{
            pt:
              1,
          }}
        >
          <Alert
            severity="info"
            variant="outlined"
          >
            Imports create a new Organization / Provider Framework with
            one Draft version. Imported content is validated before any
            Framework data is persisted. Publishing remains a separate
            governed action.
          </Alert>

          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={1}
          >
            <input
              ref={inputRef}
              type="file"
              accept=".json,application/json"
              style={{
                display:
                  'none',
              }}
              onChange={
                event => {
                  const file =
                    event.target.files
                      ?.[0] ??
                    null

                  event.target.value =
                    ''

                  void selectFile(
                    file,
                  )
                }
              }
            />

            <Button
              variant="contained"
              startIcon={
                <UploadFileRoundedIcon />
              }
              onClick={() =>
                inputRef.current
                  ?.click()
              }
              disabled={busy}
            >
              Select JSON File
            </Button>

            <Button
              variant="outlined"
              startIcon={
                <DownloadRoundedIcon />
              }
              onClick={
                downloadTemplate
              }
              disabled={busy}
            >
              Download JSON Template
            </Button>
          </Stack>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Maximum file size: 10 MB. Maximum hierarchy size: 10,000 nodes.
          </Typography>

          {fileName && (
            <Chip
              variant="outlined"
              label={
                `Selected: ${fileName}`
              }
              sx={{
                alignSelf:
                  'flex-start',
              }}
            />
          )}

          {error && (
            <Alert severity="error">
              {error}
            </Alert>
          )}

          {request && (
            <>
              <Divider />

              <Stack spacing={1}>
                <Typography
                  variant="subtitle1"
                  sx={{
                    fontWeight:
                      800,
                  }}
                >
                  Import Preview
                </Typography>

                <Typography variant="body2">
                  <strong>Framework:</strong>
                  {' '}
                  {request.name}
                  {' '}
                  ({request.code})
                </Typography>

                <Typography variant="body2">
                  <strong>Version:</strong>
                  {' '}
                  {request.versionLabel}
                  {' / '}
                  Revision
                  {' '}
                  {request.revision}
                </Typography>

                <Typography variant="body2">
                  <strong>Hierarchy nodes:</strong>
                  {' '}
                  {request.nodes.length}
                </Typography>

                <Typography variant="body2">
                  <strong>Scoring:</strong>
                  {' '}
                  {request.scoringProfile
                    ?.method ??
                    'None'}
                </Typography>
              </Stack>
            </>
          )}
        </Stack>
      </DialogContent>

      <DialogActions>
        <Button
          onClick={close}
          disabled={busy}
        >
          Cancel
        </Button>

        <Button
          variant="contained"
          onClick={() =>
            void executeImport()
          }
          disabled={
            busy ||
            !request
          }
        >
          {busy
            ? 'Importing...'
            : 'Import Framework'}
        </Button>
      </DialogActions>
    </Dialog>
  )
}