import {
  Alert,
  Autocomplete,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import type {
  AssessmentSummary,
} from '../../../../../services/api/assessments'

import type {
  OrganizationArtifactCreationDraft,
} from '../../../models/organizationArtifactCreationModel'

type Props = {
  draft:
    OrganizationArtifactCreationDraft
  eligibleAssessments:
    readonly AssessmentSummary[]
  onChange: (
    value:
      OrganizationArtifactCreationDraft,
  ) => void
}

export default function OrganizationArtifactAssessmentsStep(
  props: Props,
) {
  const selected =
    props.eligibleAssessments
      .filter(
        assessment =>
          props.draft
            .assessmentIds
            .includes(
              assessment.id,
            ),
      )

  return (
    <Stack spacing={2.25}>
      <div>
        <Typography
          variant="h6"
          sx={{
            fontWeight:
              800,
          }}
        >
          Assessments Using
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          Optionally associate the new Organization Artifact to active Assessments using the same exact Framework Version.
        </Typography>
      </div>

      {!props.draft
        .frameworkVersionId && (
        <Alert severity="info">
          Select the Artifact Framework and Objectives before choosing Assessment relationships.
        </Alert>
      )}

      {props.draft
        .frameworkVersionId &&
        props.eligibleAssessments
          .length ===
          0 && (
        <Alert severity="info">
          No non-finalized Assessments use the selected exact Framework Version.
        </Alert>
      )}

      <Autocomplete
        multiple
        options={
          props.eligibleAssessments
        }
        value={
          selected
        }
        disabled={
          !props.draft
            .frameworkVersionId
        }
        isOptionEqualToValue={(
          option,
          value,
        ) =>
          option.id ===
          value.id
        }
        getOptionLabel={
          assessment =>
            assessment.name
        }
        onChange={(
          _,
          assessments,
        ) =>
          props.onChange({
            ...props.draft,

            assessmentIds:
              assessments
                .map(
                  assessment =>
                    assessment.id,
                )
                .sort(),
          })
        }
        renderInput={
          params => (
            <TextField
              {...params}
              label="Assessments"
              placeholder="Select Assessments"
              helperText="Only active Assessments on this exact Framework Version are eligible."
            />
          )
        }
      />

      {props.draft
        .assessmentIds.length >
        0 && (
        <TextField
          fullWidth
          multiline
          minRows={2}
          label="Association Reason"
          value={
            props.draft
              .assessmentLinkReason
          }
          slotProps={{
          htmlInput: {
            maxLength:
              2000,
          },
        }}
          helperText="Optional reason stored with each Assessment relationship."
          onChange={
            event =>
              props.onChange({
                ...props.draft,

                assessmentLinkReason:
                  event.target.value,
              })
          }
        />
      )}
    </Stack>
  )
}
