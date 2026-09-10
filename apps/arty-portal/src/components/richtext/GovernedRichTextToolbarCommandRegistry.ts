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
  | 'attachment'
  | 'comment'
  | 'findReplace'
  | 'clearFormatting'
  | 'expand'
  | 'wordCount'

export type GovernedRichTextToolbarCommandGroup =
  | 'history'
  | 'typography'
  | 'emphasis'
  | 'color'
  | 'alignment'
  | 'lists'
  | 'indent'
  | 'structure'
  | 'links'
  | 'media'
  | 'editing'
  | 'workspace'

export type GovernedRichTextToolbarCommandIconKey =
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
  | 'attachment'
  | 'comment'
  | 'findReplace'
  | 'clearFormatting'
  | 'expand'
  | 'more'

export type GovernedRichTextToolbarCapabilityRequirement =
  | 'none'
  | 'editable'
  | 'referenceContext'
  | 'imageAssets'
  | 'attachmentAssets'
  | 'commentContext'
  | 'expandable'

export type GovernedRichTextToolbarCommandDefinition = {
  id:
    GovernedRichTextCommandId

  label:
    string

  icon:
    GovernedRichTextToolbarCommandIconKey

  group:
    GovernedRichTextToolbarCommandGroup

  tooltip:
    string

  shortcut:
    string |
    null

  supportedProfiles:
    readonly GovernedRichTextToolbarProfileId[]

  permissionRequirement:
    GovernedRichTextToolbarCapabilityRequirement
}

export type GovernedRichTextToolbarCommandRuntimeBinding = {
  isActive: () => boolean

  canExecute: () => boolean

  execute: () => void
}

export type GovernedRichTextToolbarResolvedCommand =
  GovernedRichTextToolbarCommandDefinition &
  GovernedRichTextToolbarCommandRuntimeBinding

const allProfiles:
  readonly GovernedRichTextToolbarProfileId[] =
    [
      'fullDocument',
      'enterpriseNarrative',
      'compactNarrative',
    ]

const fullAndEnterpriseProfiles:
  readonly GovernedRichTextToolbarProfileId[] =
    [
      'fullDocument',
      'enterpriseNarrative',
    ]

const commandOrder:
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
      'attachment',
      'comment',
      'findReplace',
      'clearFormatting',
      'expand',
      'wordCount',
    ]

export const governedRichTextToolbarCommandRegistry:
  Readonly<
    Record<
      GovernedRichTextCommandId,
      GovernedRichTextToolbarCommandDefinition
    >
  > = {
    undo: {
      id: 'undo',
      label: 'Undo',
      icon: 'undo',
      group: 'history',
      tooltip: 'Undo',
      shortcut: 'Ctrl+Z',
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    redo: {
      id: 'redo',
      label: 'Redo',
      icon: 'redo',
      group: 'history',
      tooltip: 'Redo',
      shortcut: 'Ctrl+Y / Ctrl+Shift+Z',
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    style: {
      id: 'style',
      label: 'Text style',
      icon: 'style',
      group: 'typography',
      tooltip: 'Text style',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    fontFamily: {
      id: 'fontFamily',
      label: 'Font family',
      icon: 'fontFamily',
      group: 'typography',
      tooltip: 'Font family',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    fontSize: {
      id: 'fontSize',
      label: 'Font size',
      icon: 'fontSize',
      group: 'typography',
      tooltip: 'Font size',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    bold: {
      id: 'bold',
      label: 'Bold',
      icon: 'bold',
      group: 'emphasis',
      tooltip: 'Bold',
      shortcut: 'Ctrl+B',
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    italic: {
      id: 'italic',
      label: 'Italic',
      icon: 'italic',
      group: 'emphasis',
      tooltip: 'Italic',
      shortcut: 'Ctrl+I',
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    underline: {
      id: 'underline',
      label: 'Underline',
      icon: 'underline',
      group: 'emphasis',
      tooltip: 'Underline',
      shortcut: 'Ctrl+U',
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    strike: {
      id: 'strike',
      label: 'Strikethrough',
      icon: 'strike',
      group: 'emphasis',
      tooltip: 'Strikethrough',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    textColor: {
      id: 'textColor',
      label: 'Text color',
      icon: 'textColor',
      group: 'color',
      tooltip: 'Text color',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    highlight: {
      id: 'highlight',
      label: 'Highlight',
      icon: 'highlight',
      group: 'color',
      tooltip: 'Highlight color',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    alignment: {
      id: 'alignment',
      label: 'Alignment',
      icon: 'alignment',
      group: 'alignment',
      tooltip: 'Text alignment',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    bulletList: {
      id: 'bulletList',
      label: 'Bulleted list',
      icon: 'bulletList',
      group: 'lists',
      tooltip: 'Bulleted list',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    orderedList: {
      id: 'orderedList',
      label: 'Numbered list',
      icon: 'orderedList',
      group: 'lists',
      tooltip: 'Numbered list',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    indent: {
      id: 'indent',
      label: 'Indent',
      icon: 'indent',
      group: 'indent',
      tooltip: 'Increase or decrease indent',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    blockquote: {
      id: 'blockquote',
      label: 'Block quote',
      icon: 'blockquote',
      group: 'structure',
      tooltip: 'Block quote',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    table: {
      id: 'table',
      label: 'Table',
      icon: 'table',
      group: 'structure',
      tooltip: 'Insert table',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    horizontalRule: {
      id: 'horizontalRule',
      label: 'Horizontal rule',
      icon: 'horizontalRule',
      group: 'structure',
      tooltip: 'Horizontal rule',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'editable',
    },

    externalLink: {
      id: 'externalLink',
      label: 'External link',
      icon: 'externalLink',
      group: 'links',
      tooltip: 'Insert or edit external link',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    internalArtyLink: {
      id: 'internalArtyLink',
      label: 'Arty link',
      icon: 'internalArtyLink',
      group: 'links',
      tooltip: 'Link to Arty Object',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'referenceContext',
    },

    artyReference: {
      id: 'artyReference',
      label: '@ Reference',
      icon: 'artyReference',
      group: 'links',
      tooltip: '@ Reference',
      shortcut: '@',
      supportedProfiles: allProfiles,
      permissionRequirement: 'referenceContext',
    },

    image: {
      id: 'image',
      label: 'Image',
      icon: 'image',
      group: 'media',
      tooltip: 'Insert governed image',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'imageAssets',
    },

    attachment: {
      id: 'attachment',
      label: 'Attachment',
      icon: 'attachment',
      group: 'media',
      tooltip: 'Insert governed attachment',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'attachmentAssets',
    },

    comment: {
      id: 'comment',
      label: 'Comment',
      icon: 'comment',
      group: 'editing',
      tooltip: 'Add comment to selection',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'commentContext',
    },

    findReplace: {
      id: 'findReplace',
      label: 'Find and Replace',
      icon: 'findReplace',
      group: 'editing',
      tooltip: 'Find and Replace',
      shortcut: 'Ctrl+F',
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'none',
    },

    clearFormatting: {
      id: 'clearFormatting',
      label: 'Clear formatting',
      icon: 'clearFormatting',
      group: 'editing',
      tooltip: 'Clear text formatting',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'editable',
    },

    expand: {
      id: 'expand',
      label: 'Expanded editor',
      icon: 'expand',
      group: 'workspace',
      tooltip: 'Expand editor',
      shortcut: null,
      supportedProfiles: allProfiles,
      permissionRequirement: 'expandable',
    },

    wordCount: {
      id: 'wordCount',
      label: 'Word count',
      icon: 'more',
      group: 'workspace',
      tooltip: 'More',
      shortcut: null,
      supportedProfiles: fullAndEnterpriseProfiles,
      permissionRequirement: 'none',
    },
  }

export const governedRichTextToolbarCommandOrder =
  commandOrder

export function resolveGovernedRichTextCommandDefinition(
  commandId:
    GovernedRichTextCommandId,
) {
  return governedRichTextToolbarCommandRegistry[
    commandId
  ]
}

export function resolveGovernedRichTextCommandsForProfile(
  profile:
    GovernedRichTextToolbarProfileId,
) {
  return commandOrder.filter(
    commandId =>
      governedRichTextToolbarCommandRegistry[
        commandId
      ].supportedProfiles.includes(
        profile,
      ),
  )
}

export function bindGovernedRichTextToolbarCommand(
  commandId:
    GovernedRichTextCommandId,
  runtime:
    GovernedRichTextToolbarCommandRuntimeBinding,
):
  GovernedRichTextToolbarResolvedCommand {
  return {
    ...resolveGovernedRichTextCommandDefinition(
      commandId,
    ),
    ...runtime,
  }
}
