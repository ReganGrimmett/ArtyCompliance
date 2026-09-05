import {
 describe,
 expect,
 it,
} from "vitest"

import workspaceSource from "./ArtifactWorkspaceExperience.tsx?raw"
import tableSource from "./ArtifactInventoryTable.tsx?raw"
import toolbarSource from "./ArtifactInventoryToolbar.tsx?raw"
import inventorySource from "./ArtifactDefinitionInventory.tsx?raw"
import preferenceSource from "./ArtifactInventoryPreferenceModel.ts?raw"
import itemSource from "./ArtifactInventoryItemModel.ts?raw"

describe(
 "Artifact Inventory server-backed contracts",
 () => {

  it(
   "sends sort filter pagination and archive state to backend",
   () => {

    for(
     const marker
     of [
      "includeArchived:",
      "status:",
      "artifactType:",
      "framework:",
      "collectionMethod:",
      "assessmentUsage:",
      "sortField:",
      "sortDirection:",
      "page:",
      "pageSize:",
     ]
    ){
     expect(workspaceSource).toContain(marker)
    }

   },
  )

  it(
   "does not filter only the loaded browser page",
   () => {

    expect(
     workspaceSource,
    ).not.toContain(
     "filterArtifactInventoryItems(",
    )

   },
  )

  it(
   "renders sortable Artifact table headers",
   () => {

    expect(tableSource).toContain("TableSortLabel")

    for(
     const field
     of [
      '"name"',
      '"artifactType"',
      '"framework"',
      '"objectiveMappingCount"',
      '"assessmentUseCount"',
      '"collectionMethod"',
      '"lastUpdated"',
      '"status"',
     ]
    ){
     expect(tableSource).toContain(field)
    }

   },
  )

  it(
   "uses shared pagination for cards and table",
   () => {

    expect(inventorySource).toContain("TablePagination")
    expect(inventorySource).toContain("totalCount")
    expect(inventorySource).toContain("pageSize")

   },
  )

  it(
   "exposes Show Archived",
   () => {

    expect(toolbarSource).toContain('label="Show Archived"')
    expect(workspaceSource).toContain("showArchived")
    expect(workspaceSource).toContain("includeArchived:")

   },
  )

  it(
   "persists presentation preference",
   () => {

    expect(preferenceSource).toContain("localStorage")
    expect(preferenceSource).toContain("viewMode")
    expect(preferenceSource).toContain("cardSize")

   },
  )

  it(
   "keeps definition-only records out of canonical inventory",
   () => {

    expect(itemSource).not.toContain("definitionItems")
    expect(itemSource).toContain("return artifacts.map")

   },
  )

 },
)