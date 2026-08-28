import type {
  AssessmentPointOfContactResult,
  AssessmentPointOfContactUserOption,
  AssessmentPointOfContactWorkspaceResult,
  OrganizationContactResult,
  ReplaceAssessmentPointsOfContactRequest,
} from '../../../services/api/assessmentPointsOfContact'

export type AssessmentPointOfContactOption = {
  key: string
  source:
    | 'ArtyUser'
    | 'StoredContact'
  artyUserId: string | null
  organizationContactId: string | null
  displayName: string
  email: string | null
  phone: string | null
  title: string | null
}

export type AssessmentPointOfContactDraft =
  AssessmentPointOfContactOption & {
    isPrimary: boolean
  }

export type OrganizationContactForm = {
  displayName: string
  email: string
  phone: string
  title: string
}

export function createOrganizationContactForm():
  OrganizationContactForm {
  return {
    displayName: '',
    email: '',
    phone: '',
    title: '',
  }
}

export function createArtyUserContactOption(
  user: AssessmentPointOfContactUserOption,
): AssessmentPointOfContactOption {
  return {
    key:
      `user:${user.userId}`,
    source:
      'ArtyUser',
    artyUserId:
      user.userId,
    organizationContactId:
      null,
    displayName:
      user.displayName,
    email:
      user.email,
    phone:
      null,
    title:
      null,
  }
}

export function createStoredContactOption(
  contact: OrganizationContactResult,
): AssessmentPointOfContactOption {
  return {
    key:
      `contact:${contact.id}`,
    source:
      'StoredContact',
    artyUserId:
      null,
    organizationContactId:
      contact.id,
    displayName:
      contact.displayName,
    email:
      contact.email,
    phone:
      contact.phone,
    title:
      contact.title,
  }
}

export function createAssignedContactDraft(
  assignment: AssessmentPointOfContactResult,
): AssessmentPointOfContactDraft {
  return {
    key:
      assignment.artyUserId
        ? `user:${assignment.artyUserId}`
        : `contact:${assignment.organizationContactId}`,
    source:
      assignment.source,
    artyUserId:
      assignment.artyUserId,
    organizationContactId:
      assignment.organizationContactId,
    displayName:
      assignment.displayName,
    email:
      assignment.email,
    phone:
      assignment.phone,
    title:
      assignment.title,
    isPrimary:
      assignment.isPrimary,
  }
}

export function createAssessmentPointOfContactDrafts(
  workspace: AssessmentPointOfContactWorkspaceResult,
) {
  return workspace.pointsOfContact.map(
    createAssignedContactDraft,
  )
}

export function mergeAssessmentContactOptions(
  options: AssessmentPointOfContactOption[],
) {
  const byKey =
    new Map<string, AssessmentPointOfContactOption>()

  for (const option of options) {
    if (!byKey.has(option.key)) {
      byKey.set(
        option.key,
        option,
      )
    }
  }

  return [
    ...byKey.values(),
  ].sort(
    (
      left,
      right,
    ) =>
      left.displayName.localeCompare(
        right.displayName,
      ),
  )
}

export function replaceDraftSelection(
  current: AssessmentPointOfContactDraft[],
  selected: AssessmentPointOfContactOption[],
) {
  const currentByKey =
    new Map(
      current.map(
        item => [
          item.key,
          item,
        ],
      ),
    )

  const next =
    selected.map(
      option => ({
        ...option,
        isPrimary:
          currentByKey.get(
            option.key,
          )?.isPrimary ??
          false,
      }),
    )

  if (
    next.length === 1 &&
    !next[0].isPrimary
  ) {
    next[0] = {
      ...next[0],
      isPrimary:
        true,
    }
  }

  return next
}

export function setPrimaryAssessmentContact(
  drafts: AssessmentPointOfContactDraft[],
  key: string,
) {
  return drafts.map(
    draft => ({
      ...draft,
      isPrimary:
        draft.key ===
        key,
    }),
  )
}

export function validateAssessmentPointOfContactDrafts(
  drafts: AssessmentPointOfContactDraft[],
) {
  if (
    drafts.filter(
      draft =>
        draft.isPrimary,
    ).length > 1
  ) {
    return 'Only one Organization Point of Contact can be Primary.'
  }

  const seen =
    new Set<string>()

  for (const draft of drafts) {
    const sourceCount =
      Number(
        Boolean(
          draft.artyUserId,
        ),
      ) +
      Number(
        Boolean(
          draft.organizationContactId,
        ),
      )

    if (sourceCount !== 1) {
      return 'Each Point of Contact must reference exactly one source.'
    }

    if (seen.has(draft.key)) {
      return 'The same Point of Contact cannot be selected more than once.'
    }

    seen.add(
      draft.key,
    )
  }

  return null
}

export function buildReplaceAssessmentPointsOfContactRequest(
  workspace: AssessmentPointOfContactWorkspaceResult,
  drafts: AssessmentPointOfContactDraft[],
): ReplaceAssessmentPointsOfContactRequest {
  const validation =
    validateAssessmentPointOfContactDrafts(
      drafts,
    )

  if (validation) {
    throw new Error(
      validation,
    )
  }

  return {
    expectedConcurrencyToken:
      workspace.concurrencyToken,

    pointsOfContact:
      drafts.map(
        draft => ({
          artyUserId:
            draft.artyUserId,
          organizationContactId:
            draft.organizationContactId,
          isPrimary:
            draft.isPrimary,
        }),
      ),
  }
}

export function normalizeOrganizationContactForm(
  form: OrganizationContactForm,
) {
  const displayName =
    form.displayName.trim()

  if (!displayName) {
    throw new Error(
      'Contact name is required.',
    )
  }

  return {
    displayName,

    email:
      form.email.trim() ||
      null,

    phone:
      form.phone.trim() ||
      null,

    title:
      form.title.trim() ||
      null,
  }
}