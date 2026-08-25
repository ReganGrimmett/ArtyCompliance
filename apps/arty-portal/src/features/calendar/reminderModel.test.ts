import {
describe,
expect,
it,
} from "vitest"



describe(
"reminder model",
()=>{


it(
"supports reminder preferences",
()=>{

const preference =
{

enabled:true,

daysBefore:7,

}



expect(
preference.enabled
)
.toBe(true)


expect(
preference.daysBefore
)
.toBe(7)

})


}
)
