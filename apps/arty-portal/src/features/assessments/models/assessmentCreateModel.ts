import type {
  CreateAssessmentRequest,
} from '../../../services/api/assessments'

import {
  isAssessmentTypeOption,
} from './assessmentTypes'
export type AssessmentCreateFormState = {
  name: string
  description: string
  frameworkId: string
  assessmentType: string
  status: string
  assessmentDate: string
}

export type AssessmentCreateFrameworkSnapshot = {
  frameworkId: string
  frameworkVersionId: string
  frameworkName: string
  level: string
  revision: string
}

export function createDefaultAssessmentForm():
  AssessmentCreateFormState {
  return {
    name: '',
    description: '',
    frameworkId: '',
    assessmentType: 'Gap',
    status: 'Scheduled',
    assessmentDate: '',
  }
}

function normalizeAssessmentDate(
  value: string,
) {
  const normalized =
    value.trim()

  if (!normalized) {
    return null
  }

  const candidate =
    `${normalized}T00:00:00.000Z`

  const parsed =
    new Date(
      candidate,
    )

  if (
    Number.isNaN(
      parsed.getTime(),
    ) ||
    parsed
      .toISOString()
      .slice(
        0,
        10,
      ) !== normalized
  ) {
    throw new Error(
      'Assessment date must be a valid calendar date.',
    )
  }

  return candidate
}

export function buildStartCleanAssessmentRequest(
  form:
    AssessmentCreateFormState,
  framework:
    AssessmentCreateFrameworkSnapshot,
): CreateAssessmentRequest {
  if (
    form.frameworkId &&
    form.frameworkId !==
      framework.frameworkId
  ) {
    throw new Error(
      'The selected framework changed before assessment creation.',
    )
  }

  const assessmentType =
    form.assessmentType.trim()

  if (
    !isAssessmentTypeOption(
      assessmentType,
    )
  ) {
    throw new Error(
      'Assessment type must be Gap, Mock, Official, or Self-Assessment.',
    )
  }
  return {
    name:
      form.name.trim(),

    description:
      form.description.trim() ||
      null,

    frameworkId:
      framework.frameworkId,

    frameworkVersionId:
      framework.frameworkVersionId,

    framework:
      framework.frameworkName.trim(),

    level:
      framework.level.trim(),

    revision:
      framework.revision.trim(),

    assessmentType,

    status:
      form.status.trim() ||
      null,

    assessmentDate:
      normalizeAssessmentDate(
        form.assessmentDate,
      ),

    requireArtifactQaApproval:
      null,

    creationMode:
      'StartClean',

    sourceTemplateId:
      null,

    sourceTemplateVersionId:
      null,

    sourceAssessmentId:
      null,

    previousAssessment:
      null,

    teamMembers:
      null,

    customFields:
      null,
  }
}