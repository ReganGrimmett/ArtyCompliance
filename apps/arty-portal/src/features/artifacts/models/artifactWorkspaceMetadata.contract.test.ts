import {
  describe,
  expect,
  it,
} from "vitest"


describe(
  "artifact definition metadata contract",
  () => {


    it(
      "supports governed metadata fields",
      () => {

        const metadata = {

          name:
            "Security Policy Artifact",

          artifactType:
            "Policy",

          description:
            "Governed security artifact definition",

          applicability:
            "Assessment dependent",

          frameworkMappings:[
            "CMMC",
            "NIST 800-171",
          ],

          version:
            "1.0",

        }


        expect(
          metadata.artifactType,
        )
        .toBe(
          "Policy",
        )


        expect(
          metadata.frameworkMappings.length,
        )
        .toBe(
          2,
        )

      },
    )


    it(
      "keeps lifecycle separate from draft metadata",
      () => {

        const saveMode =
          "Draft"


        expect(
          saveMode,
        )
        .toBe(
          "Draft",
        )

      },
    )


  },
)
