import {
 describe,
 expect,
 it,
} from "vitest"

import routerSource from "../../../../app/router.tsx?raw"

import workspaceSource from "./ArtifactWorkspaceExperience.tsx?raw"
import inventorySource from "./ArtifactDefinitionInventory.tsx?raw"
import cardSource from "./ArtifactInventoryCard.tsx?raw"
import tableSource from "./ArtifactInventoryTable.tsx?raw"
import actionsSource from "./ArtifactInventoryActions.tsx?raw"
import detailSource from "./ArtifactDetailWorkspacePage.tsx?raw"

import {
 buildArtifactWorkspaceRoute,
 resolveArtifactWorkspaceTab,
} from "../../models/artifactWorkspaceRouteModel"


describe(
 "Organization Artifact canonical inventory navigation",
 () => {

  it(
   "registers canonical Artifact ID routing",
   () => {

    expect(
     routerSource,
    )
    .toContain(
     "path: 'artifacts/:artifactId'",
    )

    expect(
     routerSource,
    )
    .toContain(
     "<ArtifactDetailWorkspacePage />",
    )

    expect(
     routerSource,
    )
    .toContain(
     "path: 'artifacts/:artifactId/edit'",
    )

    expect(
     routerSource,
    )
    .toContain(
     "<ArtifactEditPage />",
    )

   },
  )


  it(
   "builds routes from canonical Artifact IDs",
   () => {

    expect(
     buildArtifactWorkspaceRoute(
      "artifact-123",
     ),
    )
    .toBe(
     "/artifacts/artifact-123",
    )

    expect(
     buildArtifactWorkspaceRoute(
      "artifact-123",
      "assessments-using",
     ),
    )
    .toBe(
     "/artifacts/artifact-123?tab=assessments-using",
    )

   },
  )


  it(
   "never turns Artifact open into inventory search mutation",
   () => {

    const openHandler =
     workspaceSource.match(
      /const handleArtifactOpen[\s\S]*?const handleArtifactEdit/,
     )?.[0] ?? ""

    expect(
     openHandler,
    )
    .toContain(
     "artifact.artifactId",
    )

    expect(
     openHandler,
    )
    .toContain(
     "buildArtifactWorkspaceRoute",
    )

    expect(
     openHandler,
    )
    .not
    .toContain(
     "setArtifactSearch",
    )

    expect(
     openHandler,
    )
    .not
    .toContain(
     "definition.key",
    )

   },
  )


  it(
   "passes canonical Artifact inventory items through both presentation modes",
   () => {

    expect(
     inventorySource,
    )
    .toContain(
     "item: ArtifactInventoryItem",
    )

    expect(
     cardSource,
    )
    .toContain(
     'organizationArtifact',
    )

    expect(
     tableSource,
    )
    .toContain(
     'organizationArtifact',
    )

   },
  )


  it(
   "keeps action menu interaction from triggering row or card navigation",
   () => {

    expect(
     actionsSource,
    )
    .toContain(
     "event.stopPropagation()",
    )

   },
  )


  it(
   "deep links Assessment usage to the Artifact workspace tab",
   () => {

    expect(
     cardSource,
    )
    .toContain(
     'assessments-using',
    )

    expect(
     tableSource,
    )
    .toContain(
     'assessments-using',
    )

   },
  )


  it(
   "loads the workspace from the canonical Organization Artifact API",
   () => {

    expect(
     detailSource,
    )
    .toContain(
     "getOrganizationArtifact",
    )

    expect(
     detailSource,
    )
    .toContain(
     "ArtifactDetailWorkspaceHeaderPanel",
    )

    expect(
     detailSource,
    )
    .toContain(
     "ArtifactDetailWorkspaceNavigation",
    )

   },
  )


  it(
   "defaults invalid detail tabs to Overview",
   () => {

    expect(
     resolveArtifactWorkspaceTab(
      "invalid",
     ),
    )
    .toBe(
     "overview",
    )

   },
  )

 },
)
