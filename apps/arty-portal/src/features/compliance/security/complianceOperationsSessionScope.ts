import type {
  ArtySecurityContext,
} from '../../../auth/ArtySessionContext'

import {
  artyPermissions,
} from '../../../auth/permissions'

import {
  complianceOperationsPermissions as P,
} from './complianceOperationsPermissions'

import type {
  ComplianceRequestScope,
  ComplianceTarget,
} from './complianceOperationsAccess'

export function complianceOperationsTargetKind(
  context: ArtySecurityContext,
): ComplianceTarget['kind'] | null {
  if (
    context.accessPath ===
    'ProviderDelegated'
  ) {
    return 'Organization'
  }

  if (
    context.accessPath !==
    'DirectMember'
  ) {
    return null
  }

  const canUseProviderSelf =
    context.permissions.includes(
      P.workspaceView,
    ) &&
    context.permissions.includes(
      P.workspaceViewProviderSelf,
    ) &&
    context.permissions.includes(
      artyPermissions.providerOperationsView,
    )

  return canUseProviderSelf
    ? 'ProviderSelf'
    : 'Organization'
}

export function complianceOperationsRequestScope(
  context: ArtySecurityContext | null,
  workspaceSessionKey: string | null,
): ComplianceRequestScope | null {
  if (
    !context ||
    !workspaceSessionKey ||
    !context.targetOrganizationId ||
    !context.actorOrganizationId
  ) {
    return null
  }

  const kind =
    complianceOperationsTargetKind(
      context,
    )

  if (!kind) {
    return null
  }

  return {
    sessionKey:
      workspaceSessionKey,

    target: {
      kind,
      id:
        context.targetOrganizationId,
    },

    targetOrganizationId:
      context.targetOrganizationId,

    actorOrganizationId:
      context.actorOrganizationId,

    accessPath:
      context.accessPath,

    designation:
      context.designation,

    accessGrantId:
      context.accessGrantId,

    permissions:
      [...context.permissions],
  }
}