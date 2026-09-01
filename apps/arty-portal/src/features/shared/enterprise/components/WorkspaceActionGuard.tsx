import type {
  ReactNode,
} from "react"

import {
  useAccountCapabilities,
} from "../hooks/useAccountCapabilities"


type WorkspaceActionGuardProps = {
  capability:
    keyof ReturnType<
      typeof useAccountCapabilities
    >["capabilities"]

  children:
    ReactNode
}


export default function WorkspaceActionGuard(
  props: WorkspaceActionGuardProps,
){

  const {
    capabilities,
  } = useAccountCapabilities()


  if(
    capabilities[props.capability] !== true
  ){
    return null
  }


  return (
    <>
      {props.children}
    </>
  )

}
