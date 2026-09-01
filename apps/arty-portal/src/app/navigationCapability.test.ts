import {
  describe,
  expect,
  it,
} from "vitest"

import {
  navigationForAccountType,
  navigationForPermissions,
} from "./navigation"

import { artyPermissions } from "../auth/permissions"

import {
  capabilitiesForAccountMode,
} from "../features/shared/enterprise/models/accountCapabilityModel"


describe(
  "Provider and Organization navigation capabilities",
  () => {


    it(
      "shows provider-only navigation in provider mode",
      () => {

        const capabilities =
          capabilitiesForAccountMode(
            "provider",
          )


        const navigation =
          navigationForPermissions(
            navigationForAccountType(
              "provider",
            ),
            Object.values(artyPermissions),
            capabilities,
          )


        const labels =
          navigation.map(
            item => item.label,
          )


        expect(labels)
          .toContain(
            "Organizations",
          )

        expect(labels)
          .toContain(
            "Service Agreements",
          )

        expect(labels)
          .toContain(
            "Provider Operations",
          )

      },
    )


    it(
      "hides provider-only navigation in organization mode",
      () => {

        const capabilities =
          capabilitiesForAccountMode(
            "organization",
          )


        const navigation =
          navigationForPermissions(
            navigationForAccountType(
              "organization",
            ),
            Object.values(artyPermissions),
            capabilities,
          )


        const labels =
          navigation.map(
            item => item.label,
          )


        expect(labels)
          .not
          .toContain(
            "Organizations",
          )

        expect(labels)
          .not
          .toContain(
            "Service Agreements",
          )

        expect(labels)
          .not
          .toContain(
            "Provider Operations",
          )

      },
    )


    it(
      "preserves shared navigation for organizations",
      () => {

        const capabilities =
          capabilitiesForAccountMode(
            "organization",
          )


        const navigation =
          navigationForPermissions(
            navigationForAccountType(
              "organization",
            ),
            Object.values(artyPermissions),
            capabilities,
          )


        const labels =
          navigation.map(
            item => item.label,
          )


        expect(labels)
          .toContain(
            "Assessments",
          )

        expect(labels)
          .toContain(
            "Frameworks",
          )

        expect(labels)
          .toContain(
            "Artifacts",
          )

      },
    )

  },
)


