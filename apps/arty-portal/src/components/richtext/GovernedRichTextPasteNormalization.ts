import {
  Extension,
} from '@tiptap/core'

const prohibitedElementNames =
  new Set([
    'script',
    'style',
    'meta',
    'link',
    'base',
    'iframe',
    'frame',
    'frameset',
    'object',
    'embed',
    'applet',
    'svg',
    'math',
    'canvas',
    'form',
    'input',
    'button',
    'textarea',
    'select',
    'option',
    'video',
    'audio',
    'source',
    'picture',
    'img',
    'xml',
  ])

const structuralElementNames =
  new Set([
    'p',
    'h1',
    'h2',
    'h3',
    'h4',
    'h5',
    'h6',
    'blockquote',
    'ul',
    'ol',
    'li',
    'table',
    'thead',
    'tbody',
    'tfoot',
    'tr',
    'th',
    'td',
    'hr',
  ])

const supportedBulletStyles =
  new Set([
    'disc',
    'circle',
    'square',
  ])

const supportedNumberStyles =
  new Set([
    'decimal',
    'lower-alpha',
    'upper-alpha',
    'lower-roman',
    'upper-roman',
  ])

const supportedTextAlignments =
  new Set([
    'left',
    'center',
    'right',
    'justify',
  ])

const approvedClipboardFontFamilies =
  new Map<
    string,
    string
  >([
    ['aptos', 'aptos'],
    ['arial', 'arial'],
    ['calibri', 'calibri'],
    ['georgia', 'georgia'],
    [
      'times new roman',
      'times-new-roman',
    ],
    ['verdana', 'verdana'],
  ])

const approvedClipboardFontSizes =
  new Set([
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
  ])

const clipboardTextColorAliases =
  new Map<
    string,
    string
  >([
    ['black', 'black'],
    ['#000', 'black'],
    ['#000000', 'black'],
    ['rgb(0,0,0)', 'black'],

    ['#404040', 'dark-gray'],
    ['#595959', 'dark-gray'],
    ['#666666', 'dark-gray'],

    ['gray', 'gray'],
    ['grey', 'gray'],
    ['#808080', 'gray'],
    ['#7f7f7f', 'gray'],

    ['red', 'red'],
    ['#ff0000', 'red'],
    ['#c00000', 'red'],
    ['rgb(255,0,0)', 'red'],

    ['orange', 'orange'],
    ['#ffa500', 'orange'],
    ['#ed7d31', 'orange'],

    ['yellow', 'yellow'],
    ['#ffff00', 'yellow'],
    ['rgb(255,255,0)', 'yellow'],

    ['green', 'green'],
    ['#008000', 'green'],
    ['#00b050', 'green'],
    ['rgb(0,128,0)', 'green'],

    ['blue', 'blue'],
    ['#0000ff', 'blue'],
    ['#4472c4', 'blue'],
    ['#0563c1', 'blue'],
    ['rgb(0,0,255)', 'blue'],

    ['purple', 'purple'],
    ['#800080', 'purple'],
    ['#7030a0', 'purple'],
    ['rgb(128,0,128)', 'purple'],
  ])

const clipboardHighlightColorAliases =
  new Map<
    string,
    string
  >([
    ['yellow', 'yellow'],
    ['#ffff00', 'yellow'],
    ['rgb(255,255,0)', 'yellow'],

    ['green', 'green'],
    ['#00ff00', 'green'],
    ['#92d050', 'green'],

    ['blue', 'blue'],
    ['#00b0f0', 'blue'],
    ['#9dc3e6', 'blue'],

    ['pink', 'pink'],
    ['#ffc0cb', 'pink'],
    ['#ff00ff', 'pink'],

    ['orange', 'orange'],
    ['#ffa500', 'orange'],
    ['#f4b183', 'orange'],

    ['gray', 'gray'],
    ['grey', 'gray'],
    ['#d9d9d9', 'gray'],
    ['#bfbfbf', 'gray'],
  ])

const maximumTableSpan =
  20

const maximumOfficeListLevel =
  6

export const maximumGovernedRichTextClipboardHrefLength =
  2048

type OfficeListInfo = {
  level: number
  tag:
    | 'ul'
    | 'ol'
}

type OfficeListFrame = {
  level: number
  tag:
    | 'ul'
    | 'ol'
  list: HTMLElement
  lastItem:
    HTMLElement |
    null
}

function elementName(
  element: Element,
) {
  return element.tagName
    .trim()
    .toLowerCase()
}

function cleanClipboardText(
  value: string,
) {
  return Array.from(
    value,
  )
    .map(
      character => {
        const codePoint =
          character.codePointAt(
            0,
          ) ??
          0

        if (
          codePoint ===
          160
        ) {
          return ' '
        }

        if (
          codePoint ===
            0 ||
          codePoint ===
            127 ||
          codePoint ===
            8203 ||
          codePoint ===
            8204 ||
          codePoint ===
            8205 ||
          codePoint ===
            65279 ||
          (
            codePoint <
              32 &&
            codePoint !==
              9 &&
            codePoint !==
              10 &&
            codePoint !==
              13
          )
        ) {
          return ''
        }

        return character
      },
    )
    .join('')
}

function elementStyle(
  element: Element,
) {
  return (
    element as HTMLElement
  ).style
}

function isHiddenElement(
  element: Element,
) {
  if (
    element.hasAttribute(
      'hidden',
    )
  ) {
    return true
  }

  const style =
    elementStyle(
      element,
    )

  const display =
    style.display
      .trim()
      .toLowerCase()

  const visibility =
    style.visibility
      .trim()
      .toLowerCase()

  const msoHide =
    style
      .getPropertyValue(
        'mso-hide',
      )
      .trim()
      .toLowerCase()

  return (
    display ===
      'none' ||
    visibility ===
      'hidden' ||
    msoHide ===
      'all'
  )
}

function isOfficeCommentElement(
  element: Element,
) {
  const className =
    element.getAttribute(
      'class',
    ) ??
    ''

  const styleText =
    element.getAttribute(
      'style',
    ) ??
    ''

  return (
    /\bMsoComment(?:Text|Reference|Subject)?\b/i.test(
      className,
    ) ||
    styleText
      .toLowerCase()
      .includes(
        'mso-element:comment',
      )
  )
}

function isOfficeListMarker(
  element: Element,
) {
  return (
    elementName(
      element,
    ) ===
      'span' &&
    (
      element.getAttribute(
        'style',
      ) ??
      ''
    )
      .toLowerCase()
      .includes(
        'mso-list:ignore',
      )
  )
}

function officeListMarker(
  element: Element,
) {
  return Array.from(
    element.querySelectorAll(
      'span',
    ),
  ).find(
    candidate =>
      isOfficeListMarker(
        candidate,
      ),
  ) ??
    null
}

function isBulletMarker(
  value: string,
) {
  const normalized =
    value
      .trim()
      .toLowerCase()

  if (
    normalized ===
      'o'
  ) {
    return true
  }

  return /^[•·▪◦○●■□◆◇‣⁃\-–—]+$/.test(
    normalized,
  )
}

function officeListInfo(
  element: Element,
):
  OfficeListInfo |
  null {
  if (
    elementName(
      element,
    ) !==
    'p'
  ) {
    return null
  }

  const className =
    element.getAttribute(
      'class',
    ) ??
    ''

  const styleText =
    element.getAttribute(
      'style',
    ) ??
    ''

  if (
    !/\bMsoListParagraph/i.test(
      className,
    ) &&
    !styleText
      .toLowerCase()
      .includes(
        'mso-list:',
      )
  ) {
    return null
  }

  const levelMatch =
    styleText.match(
      /\blevel(\d+)\b/i,
    )

  const requestedLevel =
    levelMatch
      ? Number(
          levelMatch[1],
        )
      : 1

  const level =
    Number.isInteger(
      requestedLevel,
    )
      ? Math.max(
          1,
          Math.min(
            maximumOfficeListLevel,
            requestedLevel,
          ),
        )
      : 1

  const marker =
    officeListMarker(
      element,
    )

  const markerText =
    cleanClipboardText(
      marker?.textContent ??
      '',
    )
      .replace(
        /\s+/g,
        '',
      )

  const markerStyle =
    marker
      ?.getAttribute(
        'style',
      )
      ?.toLowerCase() ??
    ''

  const explicitlyBullet =
    markerStyle.includes(
      'mso-level-number-format:bullet',
    )

  return {
    level,
    tag:
      explicitlyBullet ||
      !markerText ||
      isBulletMarker(
        markerText,
      )
        ? 'ul'
        : 'ol',
  }
}

function officeHeadingTag(
  element: Element,
):
  | 'h1'
  | 'h2'
  | 'h3'
  | null {
  const className =
    element.getAttribute(
      'class',
    ) ??
    ''

  const heading =
    className.match(
      /\bMsoHeading([1-3])\b/i,
    )

  if (heading) {
    return `h${heading[1]}` as
      | 'h1'
      | 'h2'
      | 'h3'
  }

  if (
    /\bMsoTitle\b/i.test(
      className,
    )
  ) {
    return 'h1'
  }

  if (
    /\bMsoSubtitle\b/i.test(
      className,
    )
  ) {
    return 'h2'
  }

  return null
}

function hasStructuralChild(
  element: Element,
) {
  return Array.from(
    element.children,
  ).some(
    child =>
      structuralElementNames.has(
        elementName(
          child,
        ),
      ) ||
      Boolean(
        officeHeadingTag(
          child,
        ),
      ) ||
      Boolean(
        officeListInfo(
          child,
        ),
      ),
  )
}

function shouldDiscardElement(
  element: Element,
) {
  const name =
    elementName(
      element,
    )

  if (
    prohibitedElementNames.has(
      name,
    ) ||
    name.includes(
      ':',
    ) ||
    isHiddenElement(
      element,
    ) ||
    isOfficeCommentElement(
      element,
    )
  ) {
    return true
  }

  /*
   * Governed images and attachments must only enter the document
   * through their authenticated upload/catalog flows. Clipboard
   * HTML is never permitted to manufacture their stable identities.
   */
  if (
    element.getAttribute(
      'data-governed-image',
    ) ===
      'true' ||
    element.getAttribute(
      'data-governed-attachment',
    ) ===
      'true'
  ) {
    return true
  }

  return false
}

export function isGovernedOfficeHtml(
  html: string,
) {
  const normalized =
    html.toLowerCase()

  return (
    normalized.includes(
      'mso-',
    ) ||
    normalized.includes(
      'msonormal',
    ) ||
    normalized.includes(
      'msolistparagraph',
    ) ||
    normalized.includes(
      'urn:schemas-microsoft-com:office',
    ) ||
    normalized.includes(
      'urn:schemas-microsoft-com:vml',
    ) ||
    normalized.includes(
      'xmlns:o=',
    ) ||
    normalized.includes(
      'microsoft word',
    )
  )
}

function containsUnsafeHrefCharacter(
  value: string,
) {
  return Array.from(
    value,
  ).some(
    character => {
      const codePoint =
        character.codePointAt(
          0,
        ) ??
        0

      return (
        codePoint <
          32 ||
        codePoint ===
          127
      )
    },
  )
}

export function normalizeGovernedRichTextExternalHref(
  value:
    string |
    null |
    undefined,
) {
  const normalized =
    value?.trim() ??
    ''

  if (
    !normalized ||
    normalized.length >
      maximumGovernedRichTextClipboardHrefLength ||
    containsUnsafeHrefCharacter(
      normalized,
    ) ||
    normalized.startsWith(
      '//',
    )
  ) {
    return null
  }

  const lower =
    normalized.toLowerCase()

  return (
    lower.startsWith(
      'https://',
    ) ||
    lower.startsWith(
      'http://',
    ) ||
    lower.startsWith(
      'mailto:',
    )
  )
    ? normalized
    : null
}

function boundedTableSpan(
  value:
    string |
    null,
) {
  const parsed =
    Number.parseInt(
      value ??
        '',
      10,
    )

  if (
    !Number.isInteger(
      parsed,
    ) ||
    parsed <
      1
  ) {
    return 1
  }

  return Math.min(
    maximumTableSpan,
    parsed,
  )
}

function normalizedTextAlignment(
  element: Element,
) {
  const style =
    elementStyle(
      element,
    )

  const candidate =
    (
      style.textAlign ||
      element.getAttribute(
        'align',
      ) ||
      ''
    )
      .trim()
      .toLowerCase()

  return supportedTextAlignments.has(
    candidate,
  )
    ? candidate
    : null
}

function normalizedListStyle(
  element: Element,
  tag:
    | 'ul'
    | 'ol',
) {
  const style =
    elementStyle(
      element,
    )

  const styleCandidate =
    style.listStyleType
      .trim()
      .toLowerCase()

  if (
    tag ===
      'ul' &&
    supportedBulletStyles.has(
      styleCandidate,
    )
  ) {
    return styleCandidate
  }

  if (
    tag ===
      'ol' &&
    supportedNumberStyles.has(
      styleCandidate,
    )
  ) {
    return styleCandidate
  }

  if (
    tag ===
      'ol'
  ) {
    switch (
      element.getAttribute(
        'type',
      )
    ) {
      case 'a':
        return 'lower-alpha'

      case 'A':
        return 'upper-alpha'

      case 'i':
        return 'lower-roman'

      case 'I':
        return 'upper-roman'

      default:
        break
    }
  }

  return null
}

function normalizedCssColor(
  value: string,
) {
  return value
    .trim()
    .toLowerCase()
    .replace(
      /\s+/g,
      '',
    )
}

function normalizedClipboardFontFamily(
  element: Element,
) {
  const style =
    elementStyle(
      element,
    )

  const raw =
    (
      style.fontFamily ||
      (
        elementName(
          element,
        ) ===
          'font'
          ? element.getAttribute(
              'face',
            ) ??
            ''
          : ''
      )
    )
      .split(
        ',',
      )[0]
      ?.trim()
      .replace(
        /^['"]|['"]$/g,
        '',
      )
      .toLowerCase() ??
    ''

  return approvedClipboardFontFamilies.get(
    raw,
  ) ??
    null
}

function normalizedClipboardFontSize(
  element: Element,
) {
  const raw =
    elementStyle(
      element,
    )
      .fontSize
      .trim()
      .toLowerCase()

  if (!raw) {
    return null
  }

  const pointMatch =
    raw.match(
      /^(\d+(?:\.\d+)?)pt$/,
    )

  const numeric =
    pointMatch
      ? Number(
          pointMatch[1],
        )
      : Number(
          raw,
        )

  return (
    Number.isInteger(
      numeric,
    ) &&
    approvedClipboardFontSizes.has(
      numeric,
    )
  )
    ? numeric
    : null
}

function normalizedClipboardTextColor(
  element: Element,
) {
  const raw =
    elementStyle(
      element,
    )
      .color ||
    (
      elementName(
        element,
      ) ===
        'font'
        ? element.getAttribute(
            'color',
          ) ??
          ''
        : ''
    )

  return clipboardTextColorAliases.get(
    normalizedCssColor(
      raw,
    ),
  ) ??
    null
}

function normalizedClipboardHighlightColor(
  element: Element,
) {
  const raw =
    elementStyle(
      element,
    )
      .backgroundColor

  const mapped =
    clipboardHighlightColorAliases.get(
      normalizedCssColor(
        raw,
      ),
    )

  if (mapped) {
    return mapped
  }

  return elementName(
    element,
  ) ===
    'mark'
    ? 'yellow'
    : null
}

function inlineMarkNames(
  element: Element,
) {
  const result =
    new Set<
      | 'strong'
      | 'em'
      | 'u'
      | 's'
    >()

  const name =
    elementName(
      element,
    )

  if (
    name ===
      'strong' ||
    name ===
      'b'
  ) {
    result.add(
      'strong',
    )
  }

  if (
    name ===
      'em' ||
    name ===
      'i'
  ) {
    result.add(
      'em',
    )
  }

  if (
    name ===
      'u'
  ) {
    result.add(
      'u',
    )
  }

  if (
    name ===
      's' ||
    name ===
      'strike'
  ) {
    result.add(
      's',
    )
  }

  /*
   * <del> can be Word/Office revision-tracking output. Preserve
   * the visible text but deliberately discard revision semantics.
   */

  const style =
    elementStyle(
      element,
    )

  const fontWeight =
    style.fontWeight
      .trim()
      .toLowerCase()

  const numericWeight =
    Number.parseInt(
      fontWeight,
      10,
    )

  if (
    fontWeight ===
      'bold' ||
    fontWeight ===
      'bolder' ||
    (
      Number.isFinite(
        numericWeight,
      ) &&
      numericWeight >=
        600
    )
  ) {
    result.add(
      'strong',
    )
  }

  const fontStyle =
    style.fontStyle
      .trim()
      .toLowerCase()

  if (
    fontStyle ===
      'italic' ||
    fontStyle ===
      'oblique'
  ) {
    result.add(
      'em',
    )
  }

  const decoration =
    `${style.textDecorationLine} ${style.textDecoration}`
      .trim()
      .toLowerCase()

  if (
    decoration.includes(
      'underline',
    )
  ) {
    result.add(
      'u',
    )
  }

  if (
    decoration.includes(
      'line-through',
    )
  ) {
    result.add(
      's',
    )
  }

  return Array.from(
    result,
  )
}

function wrapInlineMarks(
  source:
    Element,
  content:
    DocumentFragment,
  targetDocument:
    Document,
) {
  const marks =
    inlineMarkNames(
      source,
    )

  let current:
    Node =
      content

  for (
    let index =
      marks.length -
      1;
    index >=
      0;
    index--
  ) {
    const wrapper =
      targetDocument.createElement(
        marks[index],
      )

    wrapper.appendChild(
      current,
    )

    current =
      wrapper
  }

  const fontFamily =
    normalizedClipboardFontFamily(
      source,
    )

  const fontSize =
    normalizedClipboardFontSize(
      source,
    )

  const textColor =
    normalizedClipboardTextColor(
      source,
    )

  if (
    fontFamily ||
    fontSize ||
    textColor
  ) {
    const presentation =
      targetDocument.createElement(
        'span',
      )

    presentation.setAttribute(
      'data-arty-text-style',
      'true',
    )

    if (fontFamily) {
      presentation.setAttribute(
        'data-font-family',
        fontFamily,
      )
    }

    if (fontSize) {
      presentation.setAttribute(
        'data-font-size',
        String(
          fontSize,
        ),
      )
    }

    if (textColor) {
      presentation.setAttribute(
        'data-text-color',
        textColor,
      )
    }

    presentation.appendChild(
      current,
    )

    current =
      presentation
  }

  const highlightColor =
    normalizedClipboardHighlightColor(
      source,
    )

  if (highlightColor) {
    const highlight =
      targetDocument.createElement(
        'mark',
      )

    highlight.setAttribute(
      'data-arty-highlight',
      'true',
    )

    highlight.setAttribute(
      'data-highlight-color',
      highlightColor,
    )

    highlight.appendChild(
      current,
    )

    current =
      highlight
  }

  return current
}

function appendReferenceAsPlainText(
  source:
    Element,
  targetParent:
    Node,
  targetDocument:
    Document,
) {
  const rawLabel =
    source.getAttribute(
      'data-display-label',
    ) ||
    source.textContent ||
    ''

  const label =
    cleanClipboardText(
      rawLabel,
    )
      .trim()

  if (!label) {
    return
  }

  targetParent.appendChild(
    targetDocument.createTextNode(
      label.startsWith(
        '@',
      )
        ? label
        : `@${label}`,
    ),
  )
}

function canonicalBlockTag(
  source: Element,
):
  string |
  null {
  const officeHeading =
    officeHeadingTag(
      source,
    )

  if (officeHeading) {
    return officeHeading
  }

  const name =
    elementName(
      source,
    )

  switch (name) {
    case 'p':
    case 'h1':
    case 'h2':
    case 'h3':
    case 'blockquote':
    case 'ul':
    case 'ol':
    case 'li':
    case 'table':
    case 'thead':
    case 'tbody':
    case 'tfoot':
    case 'tr':
    case 'th':
    case 'td':
      return name

    case 'h4':
    case 'h5':
    case 'h6':
      return 'h3'

    case 'div':
    case 'section':
    case 'article':
    case 'header':
    case 'footer':
    case 'main':
      return hasStructuralChild(
        source,
      )
        ? null
        : 'p'

    default:
      return null
  }
}

function appendOfficeListItem(
  source:
    Element,
  info:
    OfficeListInfo,
  targetParent:
    Node,
  targetDocument:
    Document,
  stack:
    OfficeListFrame[],
) {
  while (
    stack.length >
      0 &&
    stack[
      stack.length -
      1
    ].level >
      info.level
  ) {
    stack.pop()
  }

  if (
    stack.length >
      0 &&
    stack[
      stack.length -
      1
    ].level ===
      info.level &&
    stack[
      stack.length -
      1
    ].tag !==
      info.tag
  ) {
    stack.pop()
  }

  if (
    stack.length ===
      0 ||
    stack[
      stack.length -
      1
    ].level <
      info.level
  ) {
    const list =
      targetDocument.createElement(
        info.tag,
      )

    if (
      stack.length >
      0
    ) {
      const parentFrame =
        stack[
          stack.length -
          1
        ]

      let parentItem =
        parentFrame.lastItem

      if (!parentItem) {
        parentItem =
          targetDocument.createElement(
            'li',
          )

        parentFrame.list.appendChild(
          parentItem,
        )

        parentFrame.lastItem =
          parentItem
      }

      parentItem.appendChild(
        list,
      )
    } else {
      targetParent.appendChild(
        list,
      )
    }

    stack.push({
      level:
        info.level,

      tag:
        info.tag,

      list,

      lastItem:
        null,
    })
  }

  const frame =
    stack[
      stack.length -
      1
    ]

  const item =
    targetDocument.createElement(
      'li',
    )

  const content =
    targetDocument.createDocumentFragment()

  appendSanitizedChildren(
    source,
    content,
    targetDocument,
    true,
  )

  item.appendChild(
    wrapInlineMarks(
      source,
      content,
      targetDocument,
    ),
  )

  frame.list.appendChild(
    item,
  )

  frame.lastItem =
    item
}

function appendSanitizedElement(
  source:
    Element,
  targetParent:
    Node,
  targetDocument:
    Document,
  skipOfficeMarker: boolean,
) {
  if (
    skipOfficeMarker &&
    isOfficeListMarker(
      source,
    )
  ) {
    return
  }

  if (
    shouldDiscardElement(
      source,
    )
  ) {
    return
  }

  /*
   * Pasted Arty identities are deliberately degraded to ordinary
   * visible text. Only authenticated picker/comment flows may
   * create governed identity-bearing nodes and marks.
   */
  if (
    source.getAttribute(
      'data-arty-reference',
    ) ===
      'true'
  ) {
    appendReferenceAsPlainText(
      source,
      targetParent,
      targetDocument,
    )

    return
  }

  if (
    source.getAttribute(
      'data-arty-internal-link',
    ) ===
      'true' ||
    source.getAttribute(
      'data-arty-comment-anchor',
    ) ===
      'true'
  ) {
    appendSanitizedChildren(
      source,
      targetParent,
      targetDocument,
      skipOfficeMarker,
    )

    return
  }

  const name =
    elementName(
      source,
    )

  if (
    name ===
      'br' ||
    name ===
      'hr'
  ) {
    targetParent.appendChild(
      targetDocument.createElement(
        name,
      ),
    )

    return
  }

  const content =
    targetDocument.createDocumentFragment()

  appendSanitizedChildren(
    source,
    content,
    targetDocument,
    skipOfficeMarker,
  )

  const blockTag =
    canonicalBlockTag(
      source,
    )

  const isInlineSemantic =
    name ===
      'strong' ||
    name ===
      'b' ||
    name ===
      'em' ||
    name ===
      'i' ||
    name ===
      'u' ||
    name ===
      's' ||
    name ===
      'strike' ||
    name ===
      'del' ||
    name ===
      'mark' ||
    name ===
      'span' ||
    name ===
      'font'

  if (
    name ===
      'a'
  ) {
    const href =
      normalizeGovernedRichTextExternalHref(
        source.getAttribute(
          'href',
        ),
      )

    const styled =
      wrapInlineMarks(
        source,
        content,
        targetDocument,
      )

    if (!href) {
      targetParent.appendChild(
        styled,
      )

      return
    }

    const link =
      targetDocument.createElement(
        'a',
      )

    link.setAttribute(
      'href',
      href,
    )

    link.appendChild(
      styled,
    )

    targetParent.appendChild(
      link,
    )

    return
  }

  if (
    !blockTag
  ) {
    if (
      isInlineSemantic
    ) {
      targetParent.appendChild(
        wrapInlineMarks(
          source,
          content,
          targetDocument,
        ),
      )
    } else {
      targetParent.appendChild(
        content,
      )
    }

    return
  }

  const output =
    targetDocument.createElement(
      blockTag,
    )

  if (
    blockTag ===
      'p' ||
    blockTag ===
      'h1' ||
    blockTag ===
      'h2' ||
    blockTag ===
      'h3'
  ) {
    const alignment =
      normalizedTextAlignment(
        source,
      )

    if (
      alignment &&
      alignment !==
        'left'
    ) {
      output.setAttribute(
        'data-text-align',
        alignment,
      )
    }

    output.appendChild(
      wrapInlineMarks(
        source,
        content,
        targetDocument,
      ),
    )
  } else if (
    blockTag ===
      'li' ||
    blockTag ===
      'td' ||
    blockTag ===
      'th'
  ) {
    output.appendChild(
      wrapInlineMarks(
        source,
        content,
        targetDocument,
      ),
    )
  } else {
    output.appendChild(
      content,
    )
  }

  if (
    blockTag ===
      'ul' ||
    blockTag ===
      'ol'
  ) {
    const listStyle =
      normalizedListStyle(
        source,
        blockTag,
      )

    if (listStyle) {
      output.setAttribute(
        'data-list-style',
        listStyle,
      )
    }
  }

  if (
    blockTag ===
      'td' ||
    blockTag ===
      'th'
  ) {
    const colspan =
      boundedTableSpan(
        source.getAttribute(
          'colspan',
        ),
      )

    const rowspan =
      boundedTableSpan(
        source.getAttribute(
          'rowspan',
        ),
      )

    if (
      colspan >
      1
    ) {
      output.setAttribute(
        'colspan',
        String(
          colspan,
        ),
      )
    }

    if (
      rowspan >
      1
    ) {
      output.setAttribute(
        'rowspan',
        String(
          rowspan,
        ),
      )
    }
  }

  targetParent.appendChild(
    output,
  )
}

function appendSanitizedChildren(
  sourceParent:
    Node,
  targetParent:
    Node,
  targetDocument:
    Document,
  skipOfficeMarker = false,
) {
  const officeLists:
    OfficeListFrame[] =
      []

  for (
    const sourceNode
    of Array.from(
      sourceParent.childNodes,
    )
  ) {
    if (
      sourceNode.nodeType ===
        Node.COMMENT_NODE
    ) {
      continue
    }

    if (
      sourceNode.nodeType ===
        Node.TEXT_NODE
    ) {
      const text =
        cleanClipboardText(
          sourceNode.textContent ??
          '',
        )

      if (
        text.trim()
      ) {
        officeLists.length =
          0
      }

      if (text) {
        targetParent.appendChild(
          targetDocument.createTextNode(
            text,
          ),
        )
      }

      continue
    }

    if (
      sourceNode.nodeType !==
        Node.ELEMENT_NODE
    ) {
      continue
    }

    const element =
      sourceNode as
        Element

    if (
      skipOfficeMarker &&
      isOfficeListMarker(
        element,
      )
    ) {
      continue
    }

    const listInfo =
      officeListInfo(
        element,
      )

    if (listInfo) {
      appendOfficeListItem(
        element,
        listInfo,
        targetParent,
        targetDocument,
        officeLists,
      )

      continue
    }

    officeLists.length =
      0

    appendSanitizedElement(
      element,
      targetParent,
      targetDocument,
      skipOfficeMarker,
    )
  }
}

export function normalizeGovernedRichTextPastedHtml(
  html: string,
) {
  if (
    !html.trim()
  ) {
    return ''
  }

  if (
    typeof DOMParser ===
      'undefined'
  ) {
    /*
     * Browser clipboard normalization is intentionally fail-closed.
     * Server-side/non-DOM environments never synthesize paste HTML.
     */
    return ''
  }

  const parser =
    new DOMParser()

  const source =
    parser.parseFromString(
      html,
      'text/html',
    )

  const target =
    parser.parseFromString(
      '<!doctype html><html><body></body></html>',
      'text/html',
    )

  appendSanitizedChildren(
    source.body,
    target.body,
    target,
  )

  target.body.normalize()

  return target.body
    .innerHTML
    .trim()
}

export function createGovernedRichTextPasteNormalizationExtension() {
  return Extension.create({
    name:
      'governedRichTextPasteNormalization',

    /*
     * Clipboard HTML is normalized before governed reference,
     * attachment and image parsers can recognize identity-bearing
     * DOM. This is UI normalization only; persisted authority stays
     * with structured governed JSON and server-side validation.
     */
    priority:
      10000,

    transformPastedHTML(
      html,
    ) {
      return normalizeGovernedRichTextPastedHtml(
        html,
      )
    },
  })
}
