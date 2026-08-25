import {
describe,
expect,
it,
} from "vitest"



describe(
"calendar model",
()=>{


it(
"supports calendar event data",
()=>{

const event =
{

title:"Assessment kickoff",

status:"Scheduled",

}



expect(
event.status
)
.toBe("Scheduled")


})


}
)
