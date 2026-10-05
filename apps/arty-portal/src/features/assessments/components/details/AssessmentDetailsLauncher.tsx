import {
  useState,
} from 'react'

import {
  Button,
  Dialog,
  DialogContent,
  DialogTitle,
} from '@mui/material'

import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'

import {
  useAssessmentWorkspace,
} from '../workspace/useAssessmentWorkspace'

import AssessmentDetailsPage from './AssessmentDetailsPage'

export default function AssessmentDetailsLauncher() {
  const [
    open,
    setOpen,
  ] =
    useState(false)

  const {
    organizationId,
    assessmentId,
    refreshWorkspace,
  } =
    useAssessmentWorkspace()

  return (
    <>
      <Button
        variant="outlined"
        startIcon={
          <SettingsRoundedIcon />
        }
        onClick={() =>
          setOpen(true)
        }
      >
        Assessment Settings
      </Button>

      <Dialog
        open={open}
        onClose={() =>
          setOpen(false)
        }
        fullWidth
        maxWidth="xl"
      >
        <DialogTitle>
          Assessment Settings
        </DialogTitle>

        <DialogContent dividers>
          <AssessmentDetailsPage
            organizationId={
              organizationId
            }
            assessmentId={
              assessmentId
            }
            onChanged={
              refreshWorkspace
            }
          />
        </DialogContent>
      </Dialog>
    </>
  )
}
