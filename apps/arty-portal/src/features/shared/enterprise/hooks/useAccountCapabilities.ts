import {
  useDeveloperViewMode,
} from "./useDeveloperViewMode"

import {
  capabilitiesForAccountMode,
  type AccountCapabilities,
} from "../models/accountCapabilityModel"


export function useAccountCapabilities(){

  const {
    mode,
  } = useDeveloperViewMode()


  const capabilities:
    AccountCapabilities =
      capabilitiesForAccountMode(
        mode,
      )


  return {
    mode,
    capabilities,
  }

}
