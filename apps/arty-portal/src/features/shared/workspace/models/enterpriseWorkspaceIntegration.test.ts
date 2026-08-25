import {
describe,
expect,
test,
} from "vitest"

import {
visibleColumns,
} from "./enterpriseTableModel"


describe(
"enterprise workspace tables",
()=>{

test(
"returns visible columns",
()=>{

expect(
visibleColumns([
{
id:"1",
label:"Name",
visible:true
},
{
id:"2",
label:"Status",
visible:false
}
])
).toHaveLength(1)

}

)

}

)
