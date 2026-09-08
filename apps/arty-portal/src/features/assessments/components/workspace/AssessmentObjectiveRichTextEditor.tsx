import {
  useMemo,
} from 'react'

import {
  useNavigate,
} from 'react-router-dom'

import GovernedRichTextEditor
  from '../../../../components/richtext/GovernedRichTextEditor'

import {
  createGovernedRichTextReferenceContext,
} from '../../../../components/richtext/GovernedRichTextReferenceContext'

import {
  openGovernedRichTextReferenceTarget,
} from '../../../../components/richtext/GovernedRichTextReferenceNavigation'

import type {
  AssessmentObjectiveRichTextDocument,
} from '../../../../services/api/assessmentObjective'

type Props = {
  organizationId: string
  assessmentId: string
  label: string
  value:
    AssessmentObjectiveRichTextDocument | null
  disabled?: boolean
  minHeight?: number
  expandable?: boolean
  onChange: (
    value:
      AssessmentObjectiveRichTextDocument | null,
  ) => void
}

export default function AssessmentObjectiveRichTextEditor(
  props: Props,
) {
  const navigate =
    useNavigate()

  const referenceContext =
    useMemo(
      () =>
        createGovernedRichTextReferenceContext({
          organizationId:
            props.organizationId,
          currentAssessmentId:
            props.assessmentId,
          onOpenTarget:
            target =>
              openGovernedRichTextReferenceTarget(
                navigate,
                props.organizationId,
                target,
                props.assessmentId,
              ),
        }),
      [
        navigate,
        props.assessmentId,
        props.organizationId,
      ],
    )

  return (
    <GovernedRichTextEditor
      profile="enterpriseNarrative"
      referenceContext={
        referenceContext
      }
      label={
        props.label
      }
      value={
        props.value
      }
      disabled={
        props.disabled
      }
      minHeight={
        props.minHeight
      }
      expandable={
        props.expandable ??
        true
      }
      onChange={
        props.onChange
      }
    />
  )
}
