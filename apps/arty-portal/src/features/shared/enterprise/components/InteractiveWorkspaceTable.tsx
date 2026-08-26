import {
  useMemo,
  useState,
} from "react"

import {
  Box,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Typography,
} from "@mui/material"

import type {
  WorkspaceSelectionHandler,
  WorkspaceTableColumn,
} from "../models/workspaceTableModel"


type WorkspaceRow = {
  id:string
  name:string
  status:string
}


type SortDirection =
  "asc" |
  "desc"


function getCellValue(
  row:WorkspaceRow,
  field:string,
){
  switch(field){
    case "name":
      return row.name

    case "status":
      return row.status

    default:
      return ""
  }
}


export default function InteractiveWorkspaceTable(
  props:{
    title?:string
    columns:WorkspaceTableColumn[]
    rows:WorkspaceRow[]
    onSelect:WorkspaceSelectionHandler
  }
){
  const [
    sortField,
    setSortField,
  ]=useState<string|null>(
    null,
  )

  const [
    sortDirection,
    setSortDirection,
  ]=useState<SortDirection>(
    "asc",
  )


  const sortedRows=
    useMemo(
      ()=>{

        if(!sortField){
          return props.rows
        }

        return [
          ...props.rows,
        ].sort(
          (left,right)=>{

            const leftValue=
              getCellValue(
                left,
                sortField,
              )

            const rightValue=
              getCellValue(
                right,
                sortField,
              )

            const result=
              leftValue.localeCompare(
                rightValue,
                undefined,
                {
                  numeric:true,
                  sensitivity:"base",
                },
              )

            return sortDirection==="asc"
              ? result
              : -result
          },
        )

      },
      [
        props.rows,
        sortDirection,
        sortField,
      ],
    )


  function handleSort(
    field:string,
  ){
    if(sortField===field){
      setSortDirection(
        current =>
          current==="asc"
            ? "desc"
            : "asc",
      )

      return
    }

    setSortField(
      field,
    )

    setSortDirection(
      "asc",
    )
  }


  return (
    <Box
      sx={{
        minWidth:0,
      }}
    >
      {
        props.title && (
          <Typography
            variant="h6"
            sx={{
              mb:1,
            }}
          >
            {props.title}
          </Typography>
        )
      }

      <TableContainer>
        <Table
          size="small"
          aria-label={
            props.title ??
            "Workspace records"
          }
        >
          <TableHead>
            <TableRow>
              {
                props.columns.map(
                  column=>(
                    <TableCell
                      key={column.field}
                    >
                      <TableSortLabel
                        active={
                          sortField===
                          column.field
                        }
                        direction={
                          sortField===
                          column.field
                            ? sortDirection
                            : "asc"
                        }
                        onClick={
                          ()=>handleSort(
                            column.field,
                          )
                        }
                      >
                        {column.label}
                      </TableSortLabel>
                    </TableCell>
                  ),
                )
              }
            </TableRow>
          </TableHead>

          <TableBody>
            {
              sortedRows.map(
                row=>(
                  <TableRow
                    key={row.id}
                    hover
                    tabIndex={0}
                    onClick={
                      ()=>props.onSelect(
                        row.id,
                      )
                    }
                    onKeyDown={
                      event=>{

                        if(
                          event.key==="Enter" ||
                          event.key===" "
                        ){
                          event.preventDefault()

                          props.onSelect(
                            row.id,
                          )
                        }
                      }
                    }
                    sx={{
                      cursor:"pointer",
                    }}
                  >
                    {
                      props.columns.map(
                        column=>(
                          <TableCell
                            key={
                              column.field
                            }
                          >
                            {
                              getCellValue(
                                row,
                                column.field,
                              )
                            }
                          </TableCell>
                        ),
                      )
                    }
                  </TableRow>
                ),
              )
            }
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}
