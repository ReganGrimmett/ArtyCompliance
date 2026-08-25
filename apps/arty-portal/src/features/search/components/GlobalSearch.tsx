import {
searchCategories
} from "../models/searchModel"


export default function GlobalSearch(){

return (

<section>

<h2>Global Search</h2>

<input
placeholder="Search compliance objects"
/>

<ul>

{
searchCategories.map(
category =>
<li key={category}>
{category}
</li>
)
}

</ul>

</section>

)

}
