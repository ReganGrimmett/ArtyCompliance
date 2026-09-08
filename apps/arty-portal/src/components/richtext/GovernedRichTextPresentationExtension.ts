import {
  Extension,
  Mark,
  mergeAttributes,
} from '@tiptap/core'

export const governedFontFamilies = [
  {
    id: 'default',
    label: 'Default',
  },
  {
    id: 'aptos',
    label: 'Aptos',
  },
  {
    id: 'arial',
    label: 'Arial',
  },
  {
    id: 'calibri',
    label: 'Calibri',
  },
  {
    id: 'georgia',
    label: 'Georgia',
  },
  {
    id: 'times-new-roman',
    label: 'Times New Roman',
  },
  {
    id: 'verdana',
    label: 'Verdana',
  },
] as const

export const governedFontSizes = [
  10,
  11,
  12,
  14,
  16,
  18,
  20,
  24,
  28,
  32,
] as const

export const governedTextColors = [
  {
    id: 'default',
    label: 'Default',
  },
  {
    id: 'black',
    label: 'Black',
  },
  {
    id: 'dark-gray',
    label: 'Dark Gray',
  },
  {
    id: 'gray',
    label: 'Gray',
  },
  {
    id: 'red',
    label: 'Red',
  },
  {
    id: 'orange',
    label: 'Orange',
  },
  {
    id: 'yellow',
    label: 'Yellow',
  },
  {
    id: 'green',
    label: 'Green',
  },
  {
    id: 'blue',
    label: 'Blue',
  },
  {
    id: 'purple',
    label: 'Purple',
  },
] as const

export const governedHighlightColors = [
  {
    id: 'yellow',
    label: 'Yellow',
  },
  {
    id: 'green',
    label: 'Green',
  },
  {
    id: 'blue',
    label: 'Blue',
  },
  {
    id: 'pink',
    label: 'Pink',
  },
  {
    id: 'orange',
    label: 'Orange',
  },
  {
    id: 'gray',
    label: 'Gray',
  },
] as const

export const governedBulletStyles = [
  {
    id: 'disc',
    label: 'Standard',
    symbol: '•',
  },
  {
    id: 'circle',
    label: 'Circle',
    symbol: '○',
  },
  {
    id: 'square',
    label: 'Square',
    symbol: '▪',
  },
] as const

export const governedNumberStyles = [
  {
    id: 'decimal',
    label: '1, 2, 3',
  },
  {
    id: 'lower-alpha',
    label: 'a, b, c',
  },
  {
    id: 'upper-alpha',
    label: 'A, B, C',
  },
  {
    id: 'lower-roman',
    label: 'i, ii, iii',
  },
  {
    id: 'upper-roman',
    label: 'I, II, III',
  },
] as const

export const maximumGovernedIndentLevel =
  6

const fontFamilyIds =
  new Set(
    governedFontFamilies.map(
      option =>
        option.id,
    ),
  )

const fontSizes =
  new Set<number>(
    governedFontSizes,
  )

const textColorIds =
  new Set(
    governedTextColors.map(
      option =>
        option.id,
    ),
  )

const highlightColorIds =
  new Set(
    governedHighlightColors.map(
      option =>
        option.id,
    ),
  )

const bulletStyleIds =
  new Set(
    governedBulletStyles.map(
      option =>
        option.id,
    ),
  )

const numberStyleIds =
  new Set(
    governedNumberStyles.map(
      option =>
        option.id,
    ),
  )

const alignments =
  new Set([
    'left',
    'center',
    'right',
    'justify',
  ])

function normalizeToken(
  value: unknown,
  allowed:
    ReadonlySet<string>,
  fallback: string,
) {
  return (
    typeof value ===
      'string' &&
    allowed.has(
      value,
    )
  )
    ? value
    : fallback
}

function normalizeNullableToken(
  value: unknown,
  allowed:
    ReadonlySet<string>,
) {
  return (
    typeof value ===
      'string' &&
    allowed.has(
      value,
    ) &&
    value !==
      'default'
  )
    ? value
    : null
}

function normalizeFontSize(
  value: unknown,
) {
  const numeric =
    typeof value ===
      'number'
      ? value
      : Number(
          value,
        )

  return (
    Number.isInteger(
      numeric,
    ) &&
    fontSizes.has(
      numeric,
    )
  )
    ? numeric
    : null
}

export function normalizeGovernedIndentLevel(
  value: unknown,
) {
  const numeric =
    typeof value ===
      'number'
      ? value
      : Number(
          value,
        )

  if (
    !Number.isInteger(
      numeric,
    )
  ) {
    return 0
  }

  return Math.max(
    0,
    Math.min(
      maximumGovernedIndentLevel,
      numeric,
    ),
  )
}

const GovernedTextStyle =
  Mark.create({
    name:
      'textStyle',

    addAttributes() {
      return {
        fontFamily: {
          default:
            null,

          parseHTML:
            element =>
              normalizeNullableToken(
                element.getAttribute(
                  'data-font-family',
                ),
                fontFamilyIds,
              ),

          renderHTML:
            attributes =>
              attributes.fontFamily
                ? {
                    'data-font-family':
                      normalizeNullableToken(
                        attributes.fontFamily,
                        fontFamilyIds,
                      ),
                  }
                : {},
        },

        fontSize: {
          default:
            null,

          parseHTML:
            element =>
              normalizeFontSize(
                element.getAttribute(
                  'data-font-size',
                ),
              ),

          renderHTML:
            attributes => {
              const fontSize =
                normalizeFontSize(
                  attributes.fontSize,
                )

              return fontSize
                ? {
                    'data-font-size':
                      String(
                        fontSize,
                      ),
                  }
                : {}
            },
        },

        textColor: {
          default:
            null,

          parseHTML:
            element =>
              normalizeNullableToken(
                element.getAttribute(
                  'data-text-color',
                ),
                textColorIds,
              ),

          renderHTML:
            attributes =>
              attributes.textColor
                ? {
                    'data-text-color':
                      normalizeNullableToken(
                        attributes.textColor,
                        textColorIds,
                      ),
                  }
                : {},
        },
      }
    },

    parseHTML() {
      return [
        {
          tag:
            'span[data-arty-text-style="true"]',
        },
      ]
    },

    renderHTML({
      HTMLAttributes,
    }) {
      return [
        'span',
        mergeAttributes(
          {
            'data-arty-text-style':
              'true',
          },
          HTMLAttributes,
        ),
        0,
      ]
    },
  })

const GovernedHighlight =
  Mark.create({
    name:
      'highlight',

    addAttributes() {
      return {
        highlightColor: {
          default:
            'yellow',

          parseHTML:
            element =>
              normalizeToken(
                element.getAttribute(
                  'data-highlight-color',
                ),
                highlightColorIds,
                'yellow',
              ),

          renderHTML:
            attributes => ({
              'data-highlight-color':
                normalizeToken(
                  attributes.highlightColor,
                  highlightColorIds,
                  'yellow',
                ),
            }),
        },
      }
    },

    parseHTML() {
      return [
        {
          tag:
            'mark[data-arty-highlight="true"]',
        },
      ]
    },

    renderHTML({
      HTMLAttributes,
    }) {
      return [
        'mark',
        mergeAttributes(
          {
            'data-arty-highlight':
              'true',
          },
          HTMLAttributes,
        ),
        0,
      ]
    },
  })

const GovernedPresentation =
  Extension.create({
    name:
      'governedPresentation',

    addGlobalAttributes() {
      return [
        {
          types: [
            'paragraph',
          ],

          attributes: {
            paragraphStyle: {
              default:
                'normal',

              parseHTML:
                element =>
                  element.getAttribute(
                    'data-paragraph-style',
                  ) ===
                    'emphasis'
                    ? 'emphasis'
                    : 'normal',

              renderHTML:
                attributes =>
                  attributes.paragraphStyle ===
                    'emphasis'
                    ? {
                        'data-paragraph-style':
                          'emphasis',
                      }
                    : {},
            },

            textAlign: {
              default:
                'left',

              parseHTML:
                element =>
                  normalizeToken(
                    element.getAttribute(
                      'data-text-align',
                    ),
                    alignments,
                    'left',
                  ),

              renderHTML:
                attributes => {
                  const value =
                    normalizeToken(
                      attributes.textAlign,
                      alignments,
                      'left',
                    )

                  return value ===
                    'left'
                    ? {}
                    : {
                        'data-text-align':
                          value,
                      }
                },
            },

            indentLevel: {
              default:
                0,

              parseHTML:
                element =>
                  normalizeGovernedIndentLevel(
                    element.getAttribute(
                      'data-indent-level',
                    ),
                  ),

              renderHTML:
                attributes => {
                  const value =
                    normalizeGovernedIndentLevel(
                      attributes.indentLevel,
                    )

                  return value ===
                    0
                    ? {}
                    : {
                        'data-indent-level':
                          String(
                            value,
                          ),
                      }
                },
            },
          },
        },

        {
          types: [
            'heading',
          ],

          attributes: {
            textAlign: {
              default:
                'left',

              parseHTML:
                element =>
                  normalizeToken(
                    element.getAttribute(
                      'data-text-align',
                    ),
                    alignments,
                    'left',
                  ),

              renderHTML:
                attributes => {
                  const value =
                    normalizeToken(
                      attributes.textAlign,
                      alignments,
                      'left',
                    )

                  return value ===
                    'left'
                    ? {}
                    : {
                        'data-text-align':
                          value,
                      }
                },
            },

            indentLevel: {
              default:
                0,

              parseHTML:
                element =>
                  normalizeGovernedIndentLevel(
                    element.getAttribute(
                      'data-indent-level',
                    ),
                  ),

              renderHTML:
                attributes => {
                  const value =
                    normalizeGovernedIndentLevel(
                      attributes.indentLevel,
                    )

                  return value ===
                    0
                    ? {}
                    : {
                        'data-indent-level':
                          String(
                            value,
                          ),
                      }
                },
            },
          },
        },

        {
          types: [
            'bulletList',
          ],

          attributes: {
            listStyleType: {
              default:
                'disc',

              parseHTML:
                element =>
                  normalizeToken(
                    element.getAttribute(
                      'data-list-style',
                    ),
                    bulletStyleIds,
                    'disc',
                  ),

              renderHTML:
                attributes => ({
                  'data-list-style':
                    normalizeToken(
                      attributes.listStyleType,
                      bulletStyleIds,
                      'disc',
                    ),
                }),
            },
          },
        },

        {
          types: [
            'orderedList',
          ],

          attributes: {
            listStyleType: {
              default:
                'decimal',

              parseHTML:
                element =>
                  normalizeToken(
                    element.getAttribute(
                      'data-list-style',
                    ),
                    numberStyleIds,
                    'decimal',
                  ),

              renderHTML:
                attributes => ({
                  'data-list-style':
                    normalizeToken(
                      attributes.listStyleType,
                      numberStyleIds,
                      'decimal',
                    ),
                }),
            },
          },
        },
      ]
    },
  })

export function createGovernedRichTextPresentationExtensions() {
  return [
    GovernedTextStyle,
    GovernedHighlight,
    GovernedPresentation,
  ]
}
