import {
  describe,
  expect,
  it,
} from "vitest"


import ArtifactLifecycleConfirmationDialog from "./ArtifactLifecycleConfirmationDialog"



describe(
  "artifact lifecycle confirmation dialog",
  () => {


    it(
      "supports retire confirmation mode",
      () => {

        const component =
          ArtifactLifecycleConfirmationDialog({

            open:true,

            mode:"retire",

            onCancel:()=>{},

            onConfirm:()=>{},

          })


        expect(component)
          .toBeDefined()

      },
    )


    it(
      "supports delete unavailable mode",
      () => {

        const component =
          ArtifactLifecycleConfirmationDialog({

            open:true,

            mode:"delete",

            onCancel:()=>{},

            onConfirm:()=>{},

          })


        expect(component)
          .toBeDefined()

      },
    )


  },
)
