import { useId } from 'react'
import {
  Box, Button, FormControl, FormHelperText, InputLabel, MenuItem, Paper, Select, Stack, Typography,
} from '@mui/material'
import type { AssessmentControlMapProjection } from './assessmentControlMapModel'
import type { AssessmentControlMapFilters as Filters } from './assessmentControlMapState'
import { createAssessmentControlMapPresentationState } from './assessmentControlMapState'
import { requirementStatusLabel } from '../requirements/models/assessmentRequirementsExperienceModel'

function Multi<T extends string>({ label, value, options, disabled = false, onChange }: {
  label: string; value: T[]; options: { value: T; label: string }[]
  disabled?: boolean; onChange: (values: T[]) => void
}) {
  const id = useId()
  return <FormControl size="small" fullWidth disabled={disabled}>
    <InputLabel id={id}>{label}</InputLabel>
    <Select multiple labelId={id} label={label} value={value} onChange={event => {
      const values = typeof event.target.value === 'string' ? event.target.value.split(',') : event.target.value
      onChange(options.filter(option => values.includes(option.value)).map(option => option.value))
    }}>
      {options.map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
    </Select>
  </FormControl>
}
function Choice<T extends string>({ label, value, options, onChange, disabled = false, helperText }: {
  label: string; value: T; options: { value: T; label: string }[]; onChange: (value: T) => void
  disabled?: boolean; helperText?: string
}) {
  const id = useId()
  const helperId = `${id}-help`
  return <FormControl size="small" fullWidth disabled={disabled}>
    <InputLabel id={id}>{label}</InputLabel>
    <Select labelId={id} label={label} value={value}
      inputProps={helperText ? { 'aria-describedby': helperId } : undefined}
      onChange={event => {
        const option = options.find(item => item.value === event.target.value)
        if (!disabled && option) onChange(option.value)
      }}>
      {options.map(option => <MenuItem key={option.value} value={option.value}>{option.label}</MenuItem>)}
    </Select>
    {helperText ? <FormHelperText id={helperId}>{helperText}</FormHelperText> : null}
  </FormControl>
}

export default function AssessmentControlMapFilters({
  projection, value, assessorLabels, evidenceAvailable, onChange, onClose,
}: {
  projection: AssessmentControlMapProjection; value: Filters
  assessorLabels: ReadonlyMap<string, string>; evidenceAvailable: boolean
  onChange: (filters: Filters) => void; onClose: () => void
}) {
  const statuses = [...new Set(projection.objectives.map(item => item.status))].sort()
  const requestStatuses = [...new Set(projection.controls.flatMap(item => item.evidenceRequestStatuses))].sort()
  const assessors = [...new Set(projection.objectives.flatMap(item =>
    item.assignedAssessorUserId ? [item.assignedAssessorUserId] : []))].sort()
  const methods = [...new Set(projection.objectives.flatMap(item => item.assessmentMethods))].sort()
  const presenceOptions = [
    { value: 'any', label: 'Any' }, { value: 'has', label: 'Has' }, { value: 'none', label: 'None' },
  ] as const
  return <Paper component="section" variant="outlined" aria-label="Control Map filters" sx={{ p: 2, m: 2 }}>
    <Stack direction="row" sx={{ justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
      <Typography sx={{ fontWeight: 700 }}>Filter the current Assessment</Typography>
      <Box>
        <Button onClick={() => onChange(createAssessmentControlMapPresentationState(null).filters)}>Clear filters</Button>
        <Button onClick={onClose}>Close filters</Button>
      </Box>
    </Stack>
    <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', lg: 'repeat(3, minmax(0, 1fr))' } }}>
      <Multi label="Family" value={value.familyAssessmentNodeIds}
        options={projection.families.map(item => ({ value: item.assessmentFrameworkNodeId, label: `${item.code} ${item.title}` }))}
        onChange={familyAssessmentNodeIds => onChange({ ...value, familyAssessmentNodeIds })} />
      <Multi label="Assessment status" value={value.statuses}
        options={statuses.map(status => ({ value: status, label: requirementStatusLabel(status) }))}
        onChange={statuses => onChange({ ...value, statuses })} />
      <Multi label="Outstanding Evidence Request status" value={value.evidenceRequestStatuses} disabled={!evidenceAvailable}
        options={requestStatuses.map(status => ({ value: status, label: status }))}
        onChange={evidenceRequestStatuses => onChange({ ...value, evidenceRequestStatuses })} />
      <Multi label="Assigned assessor" value={value.assignedAssessorUserIds}
        options={assessors.map(id => ({ value: id, label: assessorLabels.get(id) ?? `Assessor ${id}` }))}
        onChange={assignedAssessorUserIds => onChange({ ...value, assignedAssessorUserIds })} />
      <Multi label="Assessment method" value={value.assessmentMethods}
        options={methods.map(method => ({ value: method, label: method }))}
        onChange={assessmentMethods => onChange({ ...value, assessmentMethods })} />
      <Choice label="Findings" value={value.findings} options={[...presenceOptions]}
        onChange={findings => onChange({ ...value, findings })} />
      <Choice label="Open tasks" value={value.openTasks}
        disabled={projection.openTasksAvailable !== true}
        helperText={projection.openTasksAvailable === true
          ? 'Uses active task links and canonical completion state, not total task counts.'
          : 'Open-task data is unavailable in this execution snapshot. Unknown is not zero. Clear filters or refresh the Assessment.'}
        options={[{ value: 'any', label: 'Any' }, { value: 'has', label: 'Has open tasks' }, { value: 'none', label: 'No open tasks' }]}
        onChange={openTasks => onChange({ ...value, openTasks })} />
      <Choice label="Collected evidence" value={value.evidence} options={[...presenceOptions]}
        onChange={evidence => onChange({ ...value, evidence })} />
      <Choice label="Needs Evidence" value={value.needsEvidence === null ? 'any' : String(value.needsEvidence)}
        options={[{ value: 'any', label: 'Any' }, { value: 'true', label: 'Yes' }, { value: 'false', label: 'No' }]}
        onChange={next => onChange({ ...value, needsEvidence: next === 'any' ? null : next === 'true' })} />
      <Choice label="Last updated" value={value.updatedWithinDays === null ? 'any' : String(value.updatedWithinDays)}
        options={[{ value: 'any', label: 'Any time' }, ...[7, 30, 90].map(days => ({ value: String(days), label: `Last ${days} days` }))]}
        onChange={next => onChange({ ...value, updatedWithinDays: next === 'any' ? null : Number(next) })} />
    </Box>
    <Typography variant="body2" color="text.secondary" sx={{ mt: 1.5 }}>
      Nonmatching nodes remain visible in their original positions. Objective filters intersect on the same
      Objective. Direct Family or Control task links match that branch without inventing Objective associations.
    </Typography>
  </Paper>
}
