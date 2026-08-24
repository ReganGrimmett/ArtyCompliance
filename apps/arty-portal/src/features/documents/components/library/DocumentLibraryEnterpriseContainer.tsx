import {
 useState,
} from "react"

import DocumentLibraryToolbar from "./DocumentLibraryToolbar"

import DocumentLibraryFilters from "./DocumentLibraryFilters"

import DocumentLibraryTable from "./DocumentLibraryTable"


export default function DocumentLibraryEnterpriseContainer(){

 const [
  search,
  setSearch,
 ] = useState("")


 const [
  status,
  setStatus,
 ] = useState("")


 return (

  <>

   <DocumentLibraryToolbar
    search={search}
    onSearch={setSearch}
   />


   <DocumentLibraryFilters
    status={status}
    onChange={setStatus}
   />


   <DocumentLibraryTable />

  </>

 )

}
