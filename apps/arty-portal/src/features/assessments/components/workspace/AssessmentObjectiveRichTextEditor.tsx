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

import type {
  GovernedRichTextObjectiveCommentFieldKey,
} from '../../../../services/api/governedRichTextComments'

type Props = {
  organizationId: string
  assessmentId: string
  assessmentNodeId: string
  fieldKey:
    GovernedRichTextObjectiveCommentFieldKey
  canCollaborate: boolean
  canAnchor: boolean
  label: string
  value:
    AssessmentObjectiveRichTextDocument | null
  disabled?: boolean
  minHeight?: number
  expandable?: boolean
  onRequestFlush?: () =>
    void |
    Promise<void>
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
      commentContext={{
        resourceType:
          'AssessmentObjectiveNarrative',
        organizationId:
          props.organizationId,
        assessmentId:
          props.assessmentId,
        assessmentNodeId:
          props.assessmentNodeId,
        fieldKey:
          props.fieldKey,
        canCollaborate:
          props.canCollaborate,
        canAnchor:
          props.canAnchor,
      }}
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
      onRequestFlush={
        props.onRequestFlush
      }
      onChange={
        props.onChange
      }
    />
  )
}
