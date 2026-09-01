import {
  ToggleButton,
  ToggleButtonGroup,
} from "@mui/material"

import {
  useDeveloperViewMode,
} from "../hooks/useDeveloperViewMode"


export default function DeveloperViewToggle(){

  const {
    mode,
    setMode,
  } =
    useDeveloperViewMode()


  return (

    <ToggleButtonGroup
      size="small"
      exclusive
      value={mode}
      onChange={
        (_,value)=>{
          if(value){
            setMode(value)
          }
        }
      }
    >

      <ToggleButton value="organization">
        Organization View
      </ToggleButton>

      <ToggleButton value="provider">
        Provider View
      </ToggleButton>

    </ToggleButtonGroup>

  )

}
