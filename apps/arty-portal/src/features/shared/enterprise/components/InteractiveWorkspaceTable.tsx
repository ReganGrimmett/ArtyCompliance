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
  WorkspaceSortDirection,
  WorkspaceTableColumn,
  WorkspaceTableRow,
} from "../models/workspaceTableModel"


type Props<Row extends WorkspaceTableRow> = {
  title?:string
  columns:WorkspaceTableColumn<Row>[]
  rows:Row[]
  onSelect?:WorkspaceSelectionHandler
  sortField?:string
  sortDirection?:WorkspaceSortDirection
  onSort?:
    (
      field:string,
      direction:WorkspaceSortDirection,
    )=>void
  emptyMessage?:string
}


function getRawValue<Row extends WorkspaceTableRow>(
  row:Row,
  column:WorkspaceTableColumn<Row>,
){
  if(column.getValue){
    return column.getValue(
      row,
    )
  }

  const record=
    row as Record<string,unknown>

  const value=
    record[column.field]

  if(
    typeof value === "string" ||
    typeof value === "number"
  ){
    return value
  }

  return ""
}


function compareValues(
  left:string|number|null|undefined,
  right:string|number|null|undefined,
){
  if(
    typeof left === "number" &&
    typeof right === "number"
  ){
    return left-right
  }

  return String(left ?? "")
    .localeCompare(
      String(right ?? ""),
      undefined,
      {
        numeric:true,
        sensitivity:"base",
      },
    )
}


export default function InteractiveWorkspaceTable<
  Row extends WorkspaceTableRow,
>({
  title,
  columns,
  rows,
  onSelect,
  sortField:controlledSortField,
  sortDirection:controlledSortDirection,
  onSort,
  emptyMessage="No records are available.",
}:Props<Row>){
  const [
    localSortField,
    setLocalSortField,
  ]=
    useState<string|null>(
      null,
    )

  const [
    localSortDirection,
    setLocalSortDirection,
  ]=
    useState<WorkspaceSortDirection>(
      "asc",
    )

  const sortField=
    controlledSortField ??
    localSortField

  const sortDirection=
    controlledSortDirection ??
    localSortDirection

  const usesServerSort=
    Boolean(onSort)


  const displayedRows=
    useMemo(
      ()=>{

        if(
          usesServerSort ||
          !sortField
        ){
          return rows
        }

        const column=
          columns.find(
            candidate =>
              candidate.field ===
              sortField,
          )

        if(!column){
          return rows
        }

        return [
          ...rows,
        ].sort(
          (left,right)=>{
            const result=
              compareValues(
                getRawValue(
                  left,
                  column,
                ),
                getRawValue(
                  right,
                  column,
                ),
              )

            return sortDirection === "asc"
              ? result
              : -result
          },
        )

      },
      [
        columns,
        rows,
        sortDirection,
        sortField,
        usesServerSort,
      ],
    )


  function handleSort(
    column:WorkspaceTableColumn<Row>,
  ){
    if(column.sortable === false){
      return
    }

    const nextDirection:
      WorkspaceSortDirection =
        sortField === column.field &&
        sortDirection === "asc"
          ? "desc"
          : "asc"

    if(onSort){
      onSort(
        column.field,
        nextDirection,
      )

      return
    }

    setLocalSortField(
      column.field,
    )

    setLocalSortDirection(
      nextDirection,
    )
  }


  return (
    <Box
      sx={{
        minWidth:0,
      }}
    >
      {
        title && (
          <Typography
            variant="h6"
            sx={{
              mb:1,
            }}
          >
            {title}
          </Typography>
        )
      }

      <TableContainer
        sx={{
          maxWidth:"100%",
        }}
      >
        <Table
          stickyHeader
          size="small"
          aria-label={
            title ??
            "Workspace records"
          }
          sx={{
            minWidth:760,
          }}
        >
          <TableHead>
            <TableRow>
              {
                columns.map(
                  column=>(
                    <TableCell
                      key={column.field}
                      align={
                        column.align ??
                        "left"
                      }
                      sx={{
                        minWidth:
                          column.width,
                        whiteSpace:"nowrap",
                      }}
                    >
                      {
                        column.sortable === false
                          ? column.label
                          : (
                              <TableSortLabel
                                active={
                                  sortField ===
                                  column.field
                                }
                                direction={
                                  sortField ===
                                  column.field
                                    ? sortDirection
                                    : "asc"
                                }
                                onClick={
                                  ()=>handleSort(
                                    column,
                                  )
                                }
                              >
                                {column.label}
                              </TableSortLabel>
                            )
                      }
                    </TableCell>
                  ),
                )
              }
            </TableRow>
          </TableHead>

          <TableBody>
            {
              displayedRows.length === 0 && (
                <TableRow>
                  <TableCell
                    colSpan={
                      Math.max(
                        columns.length,
                        1,
                      )
                    }
                  >
                    <Typography
                      color="text.secondary"
                      sx={{
                        py:2,
                        textAlign:"center",
                      }}
                    >
                      {emptyMessage}
                    </Typography>
                  </TableCell>
                </TableRow>
              )
            }

            {
              displayedRows.map(
                row=>(
                  <TableRow
                    key={row.id}
                    hover={
                      Boolean(onSelect)
                    }
                    tabIndex={
                      onSelect
                        ? 0
                        : undefined
                    }
                    onClick={
                      onSelect
                        ? ()=>onSelect(
                            row.id,
                          )
                        : undefined
                    }
                    onKeyDown={
                      onSelect
                        ? event=>{

                            if(
                              event.key === "Enter" ||
                              event.key === " "
                            ){
                              event.preventDefault()

                              onSelect(
                                row.id,
                              )
                            }
                          }
                        : undefined
                    }
                    sx={{
                      cursor:
                        onSelect
                          ? "pointer"
                          : "default",
                    }}
                  >
                    {
                      columns.map(
                        column=>(
                          <TableCell
                            key={
                              column.field
                            }
                            align={
                              column.align ??
                              "left"
                            }
                          >
                            {
                              column.renderCell
                                ? column.renderCell(
                                    row,
                                  )
                                : getRawValue(
                                    row,
                                    column,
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