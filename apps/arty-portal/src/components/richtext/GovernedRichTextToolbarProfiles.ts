export type GovernedRichTextToolbarProfileId =
  | 'fullDocument'
  | 'enterpriseNarrative'
  | 'compactNarrative'

export type GovernedRichTextCommandId =
  | 'undo'
  | 'redo'
  | 'style'
  | 'fontFamily'
  | 'fontSize'
  | 'bold'
  | 'italic'
  | 'underline'
  | 'strike'
  | 'textColor'
  | 'highlight'
  | 'alignment'
  | 'bulletList'
  | 'orderedList'
  | 'indent'
  | 'blockquote'
  | 'table'
  | 'horizontalRule'
  | 'externalLink'
  | 'internalArtyLink'
  | 'artyReference'
  | 'image'
  | 'clearFormatting'
  | 'expand'
  | 'wordCount'

export type GovernedRichTextToolbarProfile = {
  id:
    GovernedRichTextToolbarProfileId

  commands:
    readonly GovernedRichTextCommandId[]
}

const fullDocumentCommands:
  readonly GovernedRichTextCommandId[] =
    [
      'undo',
      'redo',
      'style',
      'fontFamily',
      'fontSize',
      'bold',
      'italic',
      'underline',
      'strike',
      'textColor',
      'highlight',
      'alignment',
      'bulletList',
      'orderedList',
      'indent',
      'blockquote',
      'table',
      'horizontalRule',
      'externalLink',
      'internalArtyLink',
      'artyReference',
      'image',
      'clearFormatting',
      'expand',
      'wordCount',
    ]

const enterpriseNarrativeCommands:
  readonly GovernedRichTextCommandId[] =
    [
      'undo',
      'redo',
      'style',
      'fontFamily',
      'fontSize',
      'bold',
      'italic',
      'underline',
      'strike',
      'textColor',
      'highlight',
      'alignment',
      'bulletList',
      'orderedList',
      'indent',
      'blockquote',
      'table',
      'horizontalRule',
      'externalLink',
      'internalArtyLink',
      'artyReference',
      'image',
      'clearFormatting',
      'expand',
      'wordCount',
    ]

const compactNarrativeCommands:
  readonly GovernedRichTextCommandId[] =
    [
      'undo',
      'redo',
      'bold',
      'italic',
      'underline',
      'bulletList',
      'orderedList',
      'indent',
      'externalLink',
      'internalArtyLink',
      'artyReference',
      'clearFormatting',
      'expand',
    ]

export const governedRichTextToolbarProfiles:
  Record<
    GovernedRichTextToolbarProfileId,
    GovernedRichTextToolbarProfile
  > = {
    fullDocument: {
      id:
        'fullDocument',
      commands:
        fullDocumentCommands,
    },

    enterpriseNarrative: {
      id:
        'enterpriseNarrative',
      commands:
        enterpriseNarrativeCommands,
    },

    compactNarrative: {
      id:
        'compactNarrative',
      commands:
        compactNarrativeCommands,
    },
  }

export function resolveGovernedRichTextToolbarProfile(
  profile:
    GovernedRichTextToolbarProfileId |
    undefined,
) {
  return governedRichTextToolbarProfiles[
    profile ??
    'enterpriseNarrative'
  ]
}
