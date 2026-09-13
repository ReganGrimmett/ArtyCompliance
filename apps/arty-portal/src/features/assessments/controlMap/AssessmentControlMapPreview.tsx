import { useEffect, useState } from 'react'
import { Alert, Box, Button, Chip, Paper, Stack, Typography } from '@mui/material'
import { getAssessmentObjectiveOperationalWorkspace } from '../../../services/api/assessmentObjective'
import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import { assessmentControlMapStatusTone } from './assessmentControlMapQuery'
import { requirementStatusLabel } from '../requirements/models/assessmentRequirementsExperienceModel'
import {
  loadAssessmentControlMapStatements, type AssessmentControlMapStatementContent,
} from './assessmentControlMapPreviewContent'

type ContentState =
  | { status: 'loading' }
  | { status: 'unavailable' }
  | { status: 'ready'; value: AssessmentControlMapStatementContent }

type Props = {
  projection: AssessmentControlMapProjection
  controlId: string
  pinned: boolean
  evidenceAvailable: boolean
  onNavigate: (id: string) => void
  onFocusControl: (id: string) => void
}

/** The caller keys this component by Control identity. Old text cannot flash under a new header. */
export default function AssessmentControlMapPreview({
  projection, controlId, pinned, evidenceAvailable, onNavigate, onFocusControl,
}: Props) {
  const control = projection.controls.find(item => item.assessmentFrameworkNodeId === controlId)
  const objectives = projection.objectives.filter(item => item.controlAssessmentNodeId === controlId)
  const [content, setContent] = useState<ContentState>({ status: 'loading' })
  const [retry, setRetry] = useState(0)

  useEffect(() => {
    let active = true
    // Hover traversals must not fan out hundreds of requests.
    const timer = window.setTimeout(() => {
      setContent({ status: 'loading' })
      void loadAssessmentControlMapStatements(projection, controlId,
        getAssessmentObjectiveOperationalWorkspace, () => !active)
        .then(value => { if (active) setContent({ status: 'ready', value }) })
        .catch(() => { if (active) setContent({ status: 'unavailable' }) })
    }, 180)
    return () => { active = false; window.clearTimeout(timer) }
  }, [projection, controlId, retry])

  if (!control) return <Alert severity="warning">The selected Control is no longer available.</Alert>
  const tone = assessmentControlMapStatusTone(control.status)
  const color = tone === 'neutral' ? 'default' as const : tone
  const textStyle = { display: 'block', whiteSpace: 'pre-wrap', overflowWrap: 'anywhere',
    fontSize: '1rem', lineHeight: 1.65 } as const
  const missing = content.status === 'loading'
    ? 'Loading canonical statement...'
    : content.status === 'unavailable'
      ? 'Statement unavailable in the current access context.'
      : 'No statement is present in this Assessment snapshot.'

  return <Stack spacing={1.75} data-testid="control-map-preview-content"
    data-preview-control-id={controlId} data-preview-pinned={pinned ? 'true' : 'false'}>
    <Box>
      <Typography variant="overline" color="text.secondary" sx={{ fontWeight: 750 }}>
        {pinned ? 'Selected Control' : 'Control preview'}
      </Typography>
      <Typography component="h3" sx={{ fontSize: '1.3rem', lineHeight: 1.35, fontWeight: 750 }}>
        {control.code}
      </Typography>
      <Typography sx={textStyle}>{control.title}</Typography>
    </Box>
    <Chip label={requirementStatusLabel(control.status)} color={color} sx={{ alignSelf: 'flex-start' }} />
    {evidenceAvailable && control.evidenceRequestStatuses.length
      ? <Typography variant="body2">Outstanding Evidence Requests: {control.evidenceRequestStatuses.join(', ')}</Typography> : null}
    {!evidenceAvailable
      ? <Typography variant="body2" color="text.secondary">Evidence Request status is not available.</Typography> : null}
    {content.status === 'unavailable'
      ? <Alert severity="warning" action={<Button onClick={() => setRetry(value => value + 1)}>Retry text</Button>}>
          Requirement text could not be loaded. No title is being substituted for the canonical statement.
        </Alert> : null}
    <Paper variant="outlined" sx={{ p: 1.5 }}>
      <Typography component="h4" sx={{ fontSize: '1rem', fontWeight: 750, mb: .75 }}>
        Requirement text
      </Typography>
      <Typography data-testid="control-map-requirement-text" sx={textStyle}>
        {content.status === 'ready' ? content.value.controlStatement ?? missing : missing}
      </Typography>
    </Paper>
    <Typography variant="body2" color="text.secondary">
      {control.progressPercent}% prepared. {control.findingCount} findings. {control.workItemCount} tasks.
      {' '}{control.collectedEvidenceCount} collected evidence items.
    </Typography>
    <Typography component="h4" sx={{ fontSize: '1rem', fontWeight: 750 }}>
      Assessment Objectives ({objectives.length})
    </Typography>
    <Stack spacing={1.25} aria-label="All Objectives for this Control">
      {objectives.map(objective =>
        <Button key={objective.assessmentFrameworkNodeId} variant="outlined"
          onClick={() => onNavigate(objective.assessmentFrameworkNodeId)}
          aria-current={projection.currentLocation?.objectiveAssessmentNodeId === objective.assessmentFrameworkNodeId
            ? 'location' : undefined}
          sx={{ justifyContent: 'flex-start', textTransform: 'none', textAlign: 'left',
            p: 1.5, display: 'block', width: '100%', color: 'text.primary' }}>
          <Typography component="span" sx={{ display: 'block', fontSize: '1rem', fontWeight: 750 }}>
            {objective.shortCode} {objective.title}
          </Typography>
          <Typography component="span" data-objective-statement={objective.assessmentFrameworkNodeId}
            sx={{ ...textStyle, mt: 1 }}>
            {content.status === 'ready'
              ? content.value.objectiveStatements.get(objective.assessmentFrameworkNodeId) ?? missing : missing}
          </Typography>
          <Typography component="span" variant="body2" sx={{ display: 'block', mt: 1 }}>
            {requirementStatusLabel(objective.status)}
          </Typography>
          <Typography component="span" variant="body2" color="primary" sx={{ display: 'block', mt: .75 }}>
            Open Objective in Assessment
          </Typography>
        </Button>,
      )}
    </Stack>
    <Button variant="contained" onClick={() => onNavigate(controlId)} sx={{ minHeight: 44 }}>
      Go to Objectives
    </Button>
    <Typography variant="body2" color="text.secondary">
      Opens this Control in the Assessment after checking pending Objective saves.
    </Typography>
    <Button onClick={() => onFocusControl(controlId)} sx={{ minHeight: 44 }}>
      Show Sub Objectives in map
    </Button>
  </Stack>
}
