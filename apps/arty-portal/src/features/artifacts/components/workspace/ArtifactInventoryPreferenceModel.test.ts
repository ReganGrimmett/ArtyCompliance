import {
 describe,
 expect,
 it,
} from "vitest"

import {
 defaultArtifactInventoryPresentationPreference,
 normalizeArtifactInventoryPresentationPreference,
} from "./ArtifactInventoryPreferenceModel"

describe(
 "Artifact Inventory presentation preference",
 () => {

  it(
   "accepts table small",
   () => {

    expect(
     normalizeArtifactInventoryPresentationPreference({
      viewMode:"table",
      cardSize:"small",
     }),
    ).toEqual({
     viewMode:"table",
     cardSize:"small",
    })

   },
  )

  it(
   "accepts card large",
   () => {

    expect(
     normalizeArtifactInventoryPresentationPreference({
      viewMode:"card",
      cardSize:"large",
     }),
    ).toEqual({
     viewMode:"card",
     cardSize:"large",
    })

   },
  )

  it(
   "rejects invalid values",
   () => {

    expect(
     normalizeArtifactInventoryPresentationPreference({
      viewMode:"grid",
      cardSize:"huge",
     }),
    ).toEqual(
     defaultArtifactInventoryPresentationPreference,
    )

   },
  )

  it(
   "rejects malformed input",
   () => {

    expect(
     normalizeArtifactInventoryPresentationPreference(
      null,
     ),
    ).toEqual(
     defaultArtifactInventoryPresentationPreference,
    )

   },
  )

  it(
   "normalizes fields independently",
   () => {

    expect(
     normalizeArtifactInventoryPresentationPreference({
      viewMode:"table",
      cardSize:"invalid",
     }),
    ).toEqual({
     viewMode:"table",
     cardSize:"medium",
    })

   },
  )

 },
)