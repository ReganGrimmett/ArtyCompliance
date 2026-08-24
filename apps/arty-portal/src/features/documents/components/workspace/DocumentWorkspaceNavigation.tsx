import {
  Tabs,
  Tab,
  Box,
} from "@mui/material"

import {
  documentWorkspaceSections,
  type DocumentWorkspaceSection,
} from "./DocumentWorkspaceSection"


interface Props {
  value: DocumentWorkspaceSection
  onChange:(value:DocumentWorkspaceSection)=>void
}


export default function DocumentWorkspaceNavigation({
  value,
  onChange,
}:Props){

  return (
    <Box
      sx={{
        borderBottom:"1px solid",
        borderColor:"divider",
      }}
    >

      <Tabs
        value={value}
        onChange={
          (_,next)=>
            onChange(next)
        }
        variant="scrollable"
      >

        {
          documentWorkspaceSections.map(
            section =>
              (
                <Tab
                  key={section.id}
                  value={section.id}
                  label={section.label}
                  sx={{
                    textTransform:"none",
                  }}
                />
              ),
          )
        }

      </Tabs>

    </Box>
  )
}
