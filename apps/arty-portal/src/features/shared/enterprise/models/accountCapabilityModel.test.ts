import {
  describe,
  expect,
  it,
} from "vitest"

import {
  capabilitiesForAccountMode,
} from "./accountCapabilityModel"


describe(
  "Account capability matrix",
  () => {


    it(
      "returns provider capabilities",
      () => {

        const capabilities =
          capabilitiesForAccountMode(
            "provider",
          )


        expect(
          capabilities.canManageOrganizations,
        )
          .toBe(true)


        expect(
          capabilities.canManageServiceAgreements,
        )
          .toBe(true)


        expect(
          capabilities.canAccessProviderOperations,
        )
          .toBe(true)

      },
    )


    it(
      "restricts provider capabilities for organizations",
      () => {

        const capabilities =
          capabilitiesForAccountMode(
            "organization",
          )


        expect(
          capabilities.canManageOrganizations,
        )
          .toBe(false)


        expect(
          capabilities.canManageServiceAgreements,
        )
          .toBe(false)


        expect(
          capabilities.canAccessProviderOperations,
        )
          .toBe(false)

      },
    )


    it(
      "keeps shared compliance capabilities available",
      () => {

        const provider =
          capabilitiesForAccountMode(
            "provider",
          )

        const organization =
          capabilitiesForAccountMode(
            "organization",
          )


        expect(
          provider.canManageAssessments,
        )
          .toBe(true)


        expect(
          organization.canManageAssessments,
        )
          .toBe(true)


        expect(
          provider.canManageArtifacts,
        )
          .toBe(true)


        expect(
          organization.canManageArtifacts,
        )
          .toBe(true)

      },
    )


  },
)


describe("Capability source regression", () => {

  it("keeps identity source provider capabilities unchanged", () => {

    const capabilities =
      capabilitiesForAccountMode(
        "provider",
        "identity",
      )

    expect(
      capabilities.canManageOrganizations,
    )
      .toBe(true)

    expect(
      capabilities.canManageServiceAgreements,
    )
      .toBe(true)

  })


  it("keeps identity source organization restrictions unchanged", () => {

    const capabilities =
      capabilitiesForAccountMode(
        "organization",
        "identity",
      )

    expect(
      capabilities.canManageOrganizations,
    )
      .toBe(false)

    expect(
      capabilities.canAccessProviderOperations,
    )
      .toBe(false)

  })


  it("allows developer override simulation without changing capability rules", () => {

    const provider =
      capabilitiesForAccountMode(
        "provider",
        "developerOverride",
      )

    const organization =
      capabilitiesForAccountMode(
        "organization",
        "developerOverride",
      )

    expect(
      provider.canManageOrganizations,
    )
      .toBe(true)

    expect(
      organization.canManageOrganizations,
    )
      .toBe(false)

    expect(
      provider.canManageAssessments,
    )
      .toBe(true)

    expect(
      organization.canManageAssessments,
    )
      .toBe(true)

  })

})
