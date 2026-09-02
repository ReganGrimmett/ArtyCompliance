import React from "react"

import {
  useState,
} from "react"

export type DeveloperViewMode =
  | "organization"
  | "provider"

const storageKey =
  "arty.developer.view-mode"

export function useDeveloperViewMode(){

  const [
    mode,
    setModeState,
  ] =
    useState<DeveloperViewMode>(
      () => {

        const stored =
          localStorage.getItem(storageKey)

        if (
          stored === "provider" ||
          stored === "organization"
        ){
          return stored
        }

        return "organization"
      }
    )


  function setMode(
    value:DeveloperViewMode,
  ){

    localStorage.setItem(
      storageKey,
      value,
    )

    setModeState(value)
  }


  return {
    mode,
    setMode,
  }

}

export function DeveloperViewModeProvider(
  props:{
    children:React.ReactNode
  },
){

  return React.createElement(
    React.Fragment,
    null,
    props.children,
  )

}
