import {
  useAccountCapabilities,
} from "./useAccountCapabilities"


export function useWorkspaceCapabilities(){

  const {
    capabilities,
  } = useAccountCapabilities()


  function can(
    capability:
      keyof typeof capabilities,
  ){

    return capabilities[capability] === true

  }


  return {
    capabilities,
    can,
  }

}
