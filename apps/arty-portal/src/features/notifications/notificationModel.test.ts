import {
describe,
expect,
it,
} from "vitest"



describe(
"notification model",
()=>{


it(
"supports notification state",
()=>{

const notification =
{

title:"Assessment update",

severity:"Warning",

read:false,

}



expect(
notification.read
)
.toBe(false)


expect(
notification.severity
)
.toBe("Warning")

})


}
)
