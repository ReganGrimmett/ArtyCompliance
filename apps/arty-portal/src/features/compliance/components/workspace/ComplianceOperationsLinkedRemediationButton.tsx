import {
  useEffect,
  useState,
} from 'react'

import {
  Button,
} from '@mui/material'

import {
  useNavigate,
} from 'react-router-dom'

import type {
  ComplianceOperationsReviewLinkedWorkReference,
} from '../../../../services/api/complianceOperationsChangeReviews'

import {
  getPoamItemRoute,
} from '../../../../services/api/findingsPoamRelationships'

import {
  useComplianceWorkspace,
} from '../../context/ComplianceOperationsWorkspaceContext'

export default function
ComplianceOperationsLinkedRemediationButton(
  props: {
    linkedWork:
      ComplianceOperationsReviewLinkedWorkReference
  },
) {
  const navigate =
    useNavigate()

  const runtime =
    useComplianceWorkspace()

  const organizationId =
    runtime.scope
      ?.targetOrganizationId ??
    null

  const resolutionKey =
    props.linkedWork.kind ===
      'POAM' &&
    organizationId
      ? `${organizationId}:${props.linkedWork.id}`
      : null

  const [
    resolvedPoam,
    setResolvedPoam,
  ] =
    useState<
      {
        key: string
        planId:
          string |
          null
      } |
      null
    >(
      null,
    )

  useEffect(
    () => {
      if (
        !resolutionKey ||
        !organizationId ||
        props.linkedWork.kind !==
          'POAM'
      ) {
        return
      }

      const controller =
        new AbortController()

      void getPoamItemRoute(
        organizationId,
        props.linkedWork.id,
        controller.signal,
      )
        .then(
          result => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setResolvedPoam({
                key:
                  resolutionKey,
                planId:
                  result.planId,
              })
            }
          },
        )
        .catch(
          () => {
            if (
              !controller
                .signal
                .aborted
            ) {
              setResolvedPoam({
                key:
                  resolutionKey,
                planId:
                  null,
              })
            }
          },
        )

      return () => {
        controller.abort()
      }
    },
    [
      organizationId,
      props.linkedWork.id,
      props.linkedWork.kind,
      resolutionKey,
    ],
  )

  let path:
    string |
    null =
      null

  let label =
    'Open linked remediation'

  if (
    props.linkedWork.kind ===
      'Task'
  ) {
    path =
      `/compliance/tasks/${props.linkedWork.id}`

    label =
      'Open linked Task'
  }

  if (
    props.linkedWork.kind ===
      'Finding'
  ) {
    path =
      `/compliance/findings/finding/${props.linkedWork.id}`

    label =
      'Open linked Finding'
  }

  if (
    props.linkedWork.kind ===
      'POAM'
  ) {
    const planId =
      resolvedPoam?.key ===
        resolutionKey
        ? resolvedPoam.planId
        : null

    if (planId) {
      path =
        `/compliance/findings/poam/${planId}`

      label =
        'Open linked POA&M'
    }
    else {
      label =
        resolvedPoam?.key ===
          resolutionKey
          ? 'Linked POA&M unavailable'
          : 'Resolving linked POA&M'
    }
  }

  return (
    <Button
      variant="outlined"
      disabled={
        !path
      }
      onClick={
        () => {
          if (path) {
            navigate(
              path,
            )
          }
        }
      }
    >
      {label}
    </Button>
  )
}
