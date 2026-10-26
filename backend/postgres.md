## Document all the learning experience here (Once the Md file is substantially large put it into the Obsidian)

### What are the concepts needs to be covered.

- Just cover what ART of Postgres does
  DML Commands
  Insert into
  Delete where
  Update set
  DDL Commands
  Create table
  alter table
  drop table
  TCL Commands
  begin transaction
  commit
  rollback
  savepoint
  prepare commit
  commit prepared
  rollback prepared
  DCL commands
  grant
  revoke
  Postgres maintenance commands
  vacuum
  analyse
  cluster
  prepare
  execute
  explain
  listen
  notify
  lock
  set

### Select command (Projection operator)

- In Postgres "FROM" is optional, you can use like select 1; or select now(); etc
- Fetch first n rows only : Is an official standard of sql of limit N.
- Why it is not recommended to do select \*
  - What is a Toast mechanism in postgres https://www.postgresql.org/docs/current/storage-toast.html understand and write something about it , take x premium tomorrow sunday 30th august 2026
  - It is better to be explicit on the name of the column getting retrieved
- Visiblity rule of select alias (select name as name2) name2 is an alias.
  - FROM, WHERE,GROUP BY, HAVING,JOIN : is executed first before SELECT. hence alias is not available here
  - ORDER BY, LIMIT/FETCH: is executed after the select clause to order or limit the resultant rows.

- Different function and operators available in postgres
  - (TODO) later get a glimpse of date/time functions and operators
- I was thinking SELECT and FROM part of same clause, but now think that FROM is a different clause -> where -> groupby->having->join-> select -> orderby
- order by has nulls first or nulls last
- Postgres also provides distinct on clause to choose columns on which entries will be distinct.
- With out ORDER BY DISTINCT ON becomes unpredictable.
- (TODO) https://www.postgresql.org/docs/current/queries-table-expressions.html#QUERIES-FROM this is next read to understand join,from clause etc.
- NULL does not mean nothing , It means UNKNOWN, whatever comparison with UNKNOWN produces UNKNOWN
- I have to start reading from WHERE again at least to understand the the not exists , what is the distinction of where , how it works as a filter.
- That said we always try to keep the where clause simple to make sure the indexing is used properly (What does it mean).
- with Where we can add and clause so that when the first condition fails it get's short circuted.
- SQL uses three valued logic (true,false,unknown)
- not exists just filters if the row was selected or not. You can simply select anything may be select 1 from table where some condition , then not exists filters the row out
- You can use order by with custom conditions like custom comparitor in c++ using CASE when status ='Power failure' then 1 else 2
- Try to understand the explain command and try to read the query planner execution
- What is table inheritance hierarchy
- This is equivalent of inheritance of OOP . You can create a parent table and child table can inherit from the parent table
- You can put additional constrain on join also for example join on x.num=y.num and y.value = 3;

## TODOS

https://www.postgresql.org/docs/current/storage-toast.html (Why it is not recommended to do select \*)
Why not to use offset,and how to implement pagination
Lateral join query what is does
Indexing

## Postgres chapter 7 (september 1st to 4th)

### Implementation progress

#### Practice database

- Created the schema manually for `customers`, `orders`, and `order_items`.
- Seeded 20 customers, 100 orders, and 200 order items.
- Kept four customers without orders so that outer-join behavior could be tested.
- Used constraints, foreign keys, identity columns, and indexes in the schema.

#### Exercise 1: Fetch orders belonging to a customer

Implemented `GET /customers/{customerId}/orders` using C# and `Npgsql`.

Concepts practiced:

- `INNER JOIN` between `orders` and `order_items`.
- Filtering rows by customer and an optional starting date.
- Grouping line items by order.
- Calculating an order total with `SUM(quantity * unit_price)`.
- Returning explicit columns and aliases instead of `SELECT *`.
- Deterministic ordering and an optional `LIMIT`.
- Supplying values through Npgsql parameters rather than interpolating them into SQL.
- Building the SQL conditionally and assigning the completed SQL to `CommandText`.
- Reading result columns with `NpgsqlDataReader` and mapping them to a C# response model.
- Returning an empty collection when a customer has no orders.

Verified behavior:

- Customer 1 returned seven orders with their calculated totals.
- Customer 20 returned an empty collection.
- The date and limit parameters changed the result as expected.

#### Exercise 2: Summarize orders for every customer

Implemented `GET /customers/order-summary` with an optional status filter.

The response contains one row per customer with the order count, total spending, and most recent order date.

Concepts practiced:

- `LEFT JOIN` preserves customers even when no matching order exists.
- A derived table can prepare a result set before it is joined to another table.
- Filtering the orders inside the derived table preserves customers without matching orders. Applying that filter carelessly after the outer join can remove the null-extended customer rows.
- Joining an order to `order_items` changes the result grain from one row per order to one row per order item.
- Because of that grain change, `COUNT(result.id)` counts line items rather than orders.
- `COUNT(DISTINCT result.id)` counts each order once while leaving all item rows available for calculating total spending.
- An alternative design is to aggregate order items inside the derived table first, producing one row per order, and then aggregate those order rows per customer.
- `COALESCE` converts the null sum for a customer with no matching orders to zero.
- `MAX(placed_at)` obtains the latest matching order date and naturally remains null when no order matches.
- The final `GROUP BY` establishes one result row per customer.
- Ordering by order count and then customer ID gives stable output.

Verified behavior:

- The endpoint returned all 20 customers without a status filter.
- The four customers without orders had a zero count, zero total, and null last-order date.
- The `pending` and `shipped` filters still returned all 20 customers; 16 had no matching orders for each filter.
- An unknown status returned all 20 customers with zero counts, zero totals, and null dates.

#### Central lesson: know the grain of every query stage

Before choosing an aggregate, identify what one row represents at that point in the query:

- Before joining `order_items`: one row represents one order.
- After joining `order_items`: one row represents one order item belonging to an order.
- After grouping by customer: one row represents one customer.

Unexpected counts and totals often come from losing track of this grain. Decide whether to use a distinct aggregate or to pre-aggregate when moving between grains.

#### Deferred application concerns

Input validation, error responses, cancellation propagation, secret storage, and other cross-cutting API concerns are intentionally deferred while the current focus remains PostgreSQL Chapter 7.

The general syntax is
[With something][select list exptressions] from [table reference,[table reference]]
SELECT a.\* FROM (my_table AS a JOIN your_table AS b ON ...) AS c : a is not available after the parenthesis.

Status:
Table function :
I have understood that table function can be part of from clause
They can be combined like table alias unset(Array[1,2,3]) as table
LATERAL allows a subquery or FROM expression to depend on rows produced by earlier FROM items.
so inside where,select,having inside a subquery, we can access the outer table.

read again
CTE

Data-modifying WITH

1. CTE can contain:
   INSERT / UPDATE / DELETE / MERGE

2. RETURNING creates the CTE's output rows.

3. Other parts should consume RETURNING
   to observe those changes.

4. DML CTEs run exactly once and to completion.

5. Sibling statements share the same snapshot;
   don't assume execution ordering.

6. Never design sibling statements to modify
   the same row.

Data-modifying WITH

1. CTE can contain:
   INSERT / UPDATE / DELETE / MERGE

2. RETURNING creates the CTE's output rows.

3. Other parts should consume RETURNING
   to observe those changes.

4. DML CTEs run exactly once and to completion.

5. Sibling statements share the same snapshot;
   don't assume execution ordering.

6. Never design sibling statements to modify
   the same row.

SELECT
FROM
WHERE
column/table aliases
expressions
DISTINCT
ORDER BY
LIMIT
OFFSET
INNER JOIN
LEFT JOIN
RIGHT JOIN
FULL OUTER JOIN
CROSS JOIN
SELF JOIN
multiple joins
GROUP BY
HAVING
COUNT / SUM / AVG / MIN / MAX
subqueries
correlated subqueries
derived tables
CTEs
UNION
UNION ALL
INTERSECT
EXCEPT
window functions
PARTITION BY
ROW_NUMBER
RANK
DENSE_RANK
pagination basics

## Chapter 7 backend mastery exercises

Reference: https://www.postgresql.org/docs/current/queries.html

The exercises below follow Chapter 7, but they are ordered by usefulness for backend work rather than by documentation section. Continue using the existing `customers`, `orders`, and `order_items` practice database unless an exercise explicitly asks for another table.

Priority meanings:

- **Core**: expected in day-to-day backend development. Complete these without hints.
- **Useful**: common enough that a backend developer should recognize and apply it.
- **Advanced**: understand the purpose and complete once; memorizing every detail is unnecessary.

For every API exercise:

1. Write and run the SQL directly before adding it to C#.
2. State what one row represents at every query stage.
3. Select explicit columns; do not use `SELECT *` in the API query.
4. Use parameters for every client-supplied value.
5. Give the final result a deterministic order.
6. Test normal results, no results, nulls, ties, and boundary values.
7. Pass the request cancellation token to every asynchronous Npgsql call.
8. Inspect important queries with `EXPLAIN (ANALYZE, BUFFERS)` after first proving correctness.

### Completed foundation

- [x] **Exercise 1 — Customer order history:** inner joins, filtering, grouping, aggregate order totals, ordering, and `LIMIT`.
- [x] **Exercise 2 — Customer order summary:** left join, derived table, optional status filter, aggregation, `COUNT(DISTINCT ...)`, `COALESCE`, and null handling.

### Phase 1 — Filtering and query semantics

The Art of Postgres (Queries)

#### Exercise 3 — Build an order search endpoint (Core)

Implement `GET /orders` with optional `status`, `customerId`, `placedFrom`, `placedTo`, `minimumTotal`, and `maximumTotal` filters.

Practice:

- Build optional predicates safely with parameters.
- Use `WHERE` for row-level filters and `HAVING` for filters that depend on an aggregate.
- Treat the time interval as half-open: `placed_at >= from AND t < to`.
- Decide and document what a missing parameter means.
- Return zero rows rather than treating an empty result as an error.

Verify:

- Supplying no filters returns every order.
- Each filter works alone and in combination.
- Orders exactly at the lower bound are included and orders exactly at the upper bound are excluded.
- `minimumTotal` does not accidentally filter individual line items before the order total is calculated.

#### Exercise 4 — Find customers with and without matching orders (Core)

Write two versions of each query below: one using `EXISTS`/`NOT EXISTS`, and one using a join.

- Customers who have at least one shipped order.
- Customers who have never placed an order.
- Customers who placed orders but have never placed a cancelled order.

Practice:

- Correlated subqueries.
- `EXISTS` as a test for the existence of a row, independent of its selected value.
- The difference between `NOT EXISTS` and `NOT IN` when nulls are possible.
- Avoiding duplicated customers from a one-to-many join.

#### Exercise 5 — Prove the `ON` versus `WHERE` outer-join difference (Core)

Starting from the customer summary, apply `status = 'shipped'` first inside the `LEFT JOIN ... ON` condition and then in the outer `WHERE` clause.

Deliver:

- Both queries and their results.
- A written explanation of why one retains customers without shipped orders and the other removes them.
- A third correct version that pre-filters orders in a derived table.

This is a critical backend skill because optional relationship filters frequently turn outer joins into accidental inner joins.

### Phase 2 — Result shape, aliases, and distinct rows

#### Exercise 6 — Design a stable API projection (Core)

Create `GET /orders/{orderId}` returning an order header and calculated fields such as `lineCount`, `itemCount`, and `totalAmount`.

Practice:

- Explicit select-list items.
- Expressions and API-friendly column labels.
- `CASE`, `COALESCE`, and type casts in the select list.
- The visibility of input column names versus output aliases.
- Mapping nullable and non-nullable result columns correctly in C#.

Verify that changing the physical column order in a table would not change the API response mapping.

#### Exercise 7 — Latest order per customer (Core)

Return at most one latest order for every customer, including customers with no orders.

Implement and compare:

1. `DISTINCT ON (customer_id)` with a matching `ORDER BY`.
2. `ROW_NUMBER() OVER (PARTITION BY customer_id ORDER BY placed_at DESC, id DESC)`.
3. `LEFT JOIN LATERAL (...) ORDER BY ... LIMIT 1`.

Verify:

- Ties in `placed_at` always pick the same order because `id` is the tiebreaker.
- Customers without orders are retained.
- Explain which version you find most readable and inspect their execution plans.

### Phase 3 — Aggregation and reporting

#### Exercise 8 — Operational order dashboard (Core)

Implement `GET /reports/orders-by-status` for a supplied date range. Return one row per status containing order count, distinct customer count, item count, revenue, average order value, and latest order time.

Practice:

- `GROUP BY` and aggregate functions.
- Conditional aggregation with `FILTER (WHERE ...)`.
- Avoiding incorrect counts after a one-to-many join.
- `HAVING` to retain only groups meeting an aggregate threshold.
- Defining a precise result grain before writing the query.

#### Exercise 9 — Multi-level sales report (Useful)

Produce totals at all of these levels in one query:

- `(order_date, status)`
- `(order_date)`
- `(status)`
- Grand total

Use `GROUPING SETS`, then reproduce a suitable version with `ROLLUP`. Use `GROUPING(...)` to distinguish a subtotal null from a real null value.

Backend lesson: these features are valuable for reporting endpoints, but ordinary CRUD APIs rarely need them. Understand them; do not force them into simple queries.

### Phase 4 — Window functions

#### Exercise 10 — Customer spending leaderboard (Core)

Implement `GET /reports/customer-leaderboard` returning each customer's spending, rank, dense rank, row number, and percentage of total revenue.

Practice:

- Aggregate first, then apply window functions to the aggregate result.
- Compare `ROW_NUMBER`, `RANK`, and `DENSE_RANK` when customers tie.
- Use an empty `OVER ()` window for a grand total.
- Keep final response ordering separate from window ordering.

#### Exercise 11 — Running totals and previous-order comparison (Core)

For one customer, return each order with:

- Its total.
- The previous order time and previous order total using `LAG`.
- The change from the previous total.
- A running lifetime spend using `SUM(...) OVER (...)`.

Specify the window frame explicitly and explain why the default frame can surprise you when ordering values contain ties.

#### Exercise 12 — Top three orders per customer (Core)

Return each customer's three highest-value orders. Include ties in one version and force exactly three rows per customer in another.

Practice:

- Ranking inside a subquery or CTE.
- Why a window-function result cannot normally be filtered in the same query level where it is computed.
- Choosing between `ROW_NUMBER`, `RANK`, and `DENSE_RANK` from product requirements.

### Phase 5 — Combining result sets

#### Exercise 13 — Unified customer activity feed (Useful)

Add a small `customer_notes` table or another customer event source. Build a feed that combines orders and notes into the same result shape using `UNION ALL`.

Each feed row should contain `customer_id`, `event_id`, `event_type`, `occurred_at`, and `description`.

Practice:

- Matching column counts and compatible data types across queries.
- Adding a discriminator such as `event_type`.
- Applying one final `ORDER BY` to the combined result.
- Understanding why `UNION ALL` is normally preferable when deduplication is not required.

#### Exercise 14 — Compare customer sets (Useful)

Use set operations to find:

- Customers who ordered in either of two date ranges (`UNION`).
- Customers who ordered in both ranges (`INTERSECT`).
- Customers who ordered in the first range but not the second (`EXCEPT`).

Repeat one query with `UNION ALL` and explain duplicate handling. Add parentheses when a branch needs its own `ORDER BY` or `LIMIT`.

### Phase 6 — Sorting and production pagination

#### Exercise 15 — Multi-column dynamic sorting (Core)

Extend an order-list endpoint to support a small allowlist of sort modes: newest, oldest, highest value, and status then newest.

Practice:

- Multiple sort keys and mixed ascending/descending directions.
- `NULLS FIRST` and `NULLS LAST`.
- Always appending a unique tiebreaker such as `id`.
- Mapping an API enum to predefined SQL fragments; never place unchecked user input into `ORDER BY`.

#### Exercise 16 — Offset pagination and its limits (Core)

Implement page-number pagination using `LIMIT` and `OFFSET`.

Verify:

- Every page has a deterministic order.
- Page boundaries contain no duplicates when the data is unchanged.
- Insert an order between fetching page 1 and page 2 and observe whether rows shift.
- Compare `EXPLAIN (ANALYZE, BUFFERS)` for offsets 0, 100, 10,000, and 100,000 after generating enough test data.

Write down why PostgreSQL still has to compute skipped rows and when offset pagination remains acceptable.

#### Exercise 17 — Keyset/cursor pagination (Core)

Replace the previous exercise with cursor pagination ordered by `(placed_at DESC, id DESC)`.

API inputs:

- `pageSize`
- Optional `beforePlacedAt`
- Optional `beforeOrderId`

Practice:

- Composite comparison: `(placed_at, id) < (@beforePlacedAt, @beforeOrderId)`.
- Matching the comparison direction to the sort direction.
- Fetching `pageSize + 1` rows to calculate `hasNextPage`.
- Returning an opaque next cursor to the client.
- Adding and validating an index beginning with the equality-filter columns and followed by the ordering columns.

Verify page traversal while concurrent inserts occur. Document the tradeoff: keyset pagination supports next/previous traversal efficiently but does not naturally jump to an arbitrary page number.

### Phase 7 — `VALUES`, table functions, and `LATERAL`

#### Exercise 18 — Join request data with database data using `VALUES` (Useful)

Given a small batch of requested order IDs and client correlation IDs, represent them as a typed `VALUES` table and left join it to `orders`.

Return one row for every requested ID, including IDs that do not exist.

Practice:

- Treating constants as a table.
- Giving the table and its columns aliases.
- Explicit casts when PostgreSQL cannot infer a parameter type.
- Preserving input-to-output correlation in a small batch request.

For large or variable batches, also learn the practical alternatives: array parameters with `unnest`, JSON recordsets, temporary tables, or bulk loading.

#### Exercise 19 — Expand arrays with ordinality (Useful)

Pass an ordered array of order IDs, expand it with `unnest(... ) WITH ORDINALITY`, join to `orders`, and return results in the same order supplied by the caller.

Verify duplicates and missing IDs. Decide whether the endpoint should retain or remove duplicate requested IDs.

#### Exercise 20 — Top-N child rows with `LATERAL` (Useful)

For every customer, return their latest two orders using `LEFT JOIN LATERAL`. Retain customers with no orders.

Then solve the same problem with a window function and compare:

- Readability.
- Whether the query returns exactly the required grain.
- The execution plan with an index on `(customer_id, placed_at DESC, id DESC)`.

### Phase 8 — CTEs and query composition

#### Exercise 21 — Refactor a complex report with CTEs (Core)

Rewrite the customer leaderboard as named stages:

1. Compute one row per order.
2. Compute one row per customer.
3. Rank customers.
4. Select the API response shape.

Practice:

- Using CTEs to make grain changes explicit.
- Naming CTEs after the result they contain rather than the operation performed.
- Comparing the CTE version to a derived-table version for correctness and readability.

Do not assume a CTE is automatically faster or that it is always materialized.

#### Exercise 22 — Observe CTE materialization (Advanced)

Create a CTE referenced once and another referenced twice. Compare default behavior with `MATERIALIZED` and `NOT MATERIALIZED` using `EXPLAIN (ANALYZE, BUFFERS)`.

Record:

- Whether predicates were pushed into the underlying scan.
- Whether expensive work was repeated.
- Why forcing either behavior without measuring can hurt performance.

The backend goal is recognizing a performance issue during query review, not routinely adding these keywords.

#### Exercise 23 — Archive rows with a data-modifying CTE (Useful, use a transaction)

Create an `archived_orders` table in the practice database. In one statement, delete eligible old orders, capture them with `RETURNING`, and insert the returned rows into the archive table.

Practice:

- A data-modifying statement inside `WITH`.
- Consuming the `RETURNING` rows rather than expecting the modified table itself to be the CTE result.
- Verifying affected-row counts and rollback behavior.
- Understanding that sibling data-modifying CTEs share a snapshot and must not be designed to modify the same row.

Run this only against disposable practice data and wrap initial attempts in `BEGIN`/`ROLLBACK`.

### Phase 9 — Recursive queries

#### Exercise 24 — Category hierarchy API (Useful)

Add a `categories(id, parent_id, name)` table and implement:

- All descendants of a category.
- The ancestor path from a category to the root.
- A displayed depth for each result.
- Stable depth-first or breadth-first output using the documented `SEARCH` syntax or an explicit ordering column.

Practice the non-recursive seed term, `UNION ALL`, recursive term, and termination condition.

#### Exercise 25 — Prevent cycles in hierarchical data (Advanced)

Create deliberately cyclic practice data and make the recursive query safe using path tracking or the `CYCLE` clause.

Verify:

- The query terminates.
- Cyclic rows are identifiable.
- The returned path is useful for diagnosis.

Backend lesson: a recursive query must not rely on the data being perfect unless the schema independently guarantees that cycles are impossible.

### Final integration exercise

#### Exercise 26 — Production-style order browsing endpoint (Core capstone)

Build one endpoint that combines the most important Chapter 7 skills:

- Optional parameterized filters.
- Correct joins and aggregation.
- A derived table or CTE with an explicitly documented grain.
- A calculated order total.
- Deterministic allowlisted sorting.
- Keyset pagination and a next cursor.
- A stable explicit response projection.
- Cancellation propagation.

Acceptance checks:

- No SQL text is constructed from unchecked client values.
- Empty, null, tied, and boundary cases are tested.
- No duplicate or skipped rows occur while traversing unchanged data.
- The main access path is supported by an appropriate index.
- `EXPLAIN (ANALYZE, BUFFERS)` is saved and explained in plain language.
- The endpoint's result shape and pagination contract are documented.

### Recommended completion order

Complete the exercises in this order:

`3 → 4 → 5 → 6 → 7 → 8 → 10 → 11 → 12 → 15 → 16 → 17 → 21 → 26`

That sequence covers the Chapter 7 knowledge most frequently needed in backend work. Then complete exercises `9, 13, 14, 18, 19, 20, 22, 23, 24, 25` for breadth.

Chapter 7 is mastered for backend purposes when you can look at a requirement, define the result grain, write a correct parameterized query, make its ordering stable, choose pagination deliberately, and explain the important parts of its execution plan. Memorizing uncommon syntax is not the goal.

## Database indexing from 7th september - 11th september

On September 7th I went through HelloInterview database indexing chapter Here are my few learnings

- Database Index is a separate datastructure to facilitate faster read access to query (It can be both range and point query)
- I had a doubt is the datastructure stored in memory only or it can be on DISK. I now understand that they can be stored in disk. I understood the minimum unit of data which is read by the DBMS system is called pages. Don't get confused wtih the virtual memory pages and this page. Postgres by default keeps the page size to 8KB. so during each read Postgres always brings page to memory and searches for the data in that page.
- Without indexing to find a row, we have to iterate over each pages and then find the record, this is known as sequential scan or full table scan.
- With Index which itself is stored in chunk of pages but this datastructures allows to find a record in very less number of page search. But keep in mind that if the database record is very small scan can be more efficient that introducing an index due to random read nature of the data during search of the page.
- Then I went ahead and read about different indexing types (different datastructures)
- B- Tree : Each node can contain m number of TID and the number of children of each node can be m+1.
- LSM Tree : This facilitates faster writes, only reads on primary key is faster (I have not gone much into it)
- Hash based index : the data is hashed, and found out which bucket it needs to be placed.
- Inverted index : for full text search. As name suggests the word to document mapping is done here
- Geopatial index :
  - geo hash : keep on breaking the earth map to four quadrant
  - R-Tree: (This Two I am ignoring for now)
  - Quad Tree : (This one also I am ignoring for now )
  - Why composite index on B-tree still won't work, let's say we create a composite index (latitude,longitude)
  - All the location on same latitude will be kept close, but that does not mean nearby location to a particular combination of (latitude,longitude) is kept as close.
- Datbase optimization:
  - Composite index : index key is composite data types (username,date)
  - In this username is first checked for sorting and then date
  - Cover index: putting the actual data in the leaf node, instead of keeping a pointer to avoid one more disk read.

B-Tree index can provide the data in a sorted order without a separate sorting step why ?
When a composite index is created B-Tree takes order into account to sort the data inside a node , from there two combination comes up one is ASC from left to right and NULLS first , and the DESC from right to left and NULLS Last

Combining multiple indexes through Bitmap scans
This provides the ability to scan through multiple indexes and create a bit map in memory and do a ordered scan of pages to align with sequential access.
Expression on indexing is just indexing on top of experessions.
Partial indexing: indexing on subset of rows.if you know that the read always happens on a particular subset of rows based on column value, it is helpful to create indexing on that row.

By default adding an index blocks all the insert,update and delete operations. To do it concurrently you can use concurrent keyword.
But remember it can take longer and might fail.
A concurrent index can not run inside a transaction. when it fails you have to find the failed index and then rerun the index.
A unique index does not allow duplicate values on the columns which is added. NULL != NULL due to three valued logic. you can configure the index to treat the NULL as equality.

- when adding a primary key constraint, first you have to check if there is any null values coming
- stop the incoming null values
- scan for existing null values
- fix the nulls
- now add the new constraint
- now try adding unique index concurrently
- add constraint using the concurrent index

## Data modeling

Core topics:
Normalization concepts (Understand the reasoning behind them and should be able to figure out what is the issue in the design)
1NF 2NF 3NF : If you can reason about the dependency of each column have on their equivalent keys
then you have to design the tables in a way that it removes any partital and transitive dependencies
foreign keys:
UUID : random UUIDs create partitioning use sorted UUID which is helpful in B-trees
Primary Key : Unique and not null
you can add unique constraint to a row as well
Surrogate keys : Artificial keys to create deduplication instead of using composite keys.
Once I have learnt a bit of database modeling etc it will be cool to perform this kind of migration

### What did I learn through out the week

1. Database index is a datastructure in disk also to make the lookup of a row faster
2. There are multiple index types which I focused mostly on B-Tree index.
3. Other index i went through is hash based , LSM,geo hash, R-Tree etc
4. Then composite index on B-Tree understood that the ordering matters
5. I understood that postgres can use multiple index with bit map scan and then search for the rows in the ascending order
6. partial index is creating an index on the subset of rows (When creating an index put a condition which can be used to create an index on specific set of rows)
7. I spent some time on AVL tree implementation and now I have written how the rotation can happen (A blog is pending)

### Now what is the next thing

- Go a bit deeper into B-Tree index
- You can implement a B-Tree and simulate the insertion of a key and write to disk and read it back
- May be database internal chapter.
  before implementing b-tree in c-sharp,i will implement bst and avl trees in csharp and put it as an animation  
  I want to implement the B-Tree (Both In memory and Disk based) in C#

### Now that I have gone through the most of the expression of SQL and indexing now I can come back and focus on SQL Toolbox chapter of The Art of Postgres SQL

Here from 15th september - 22nd september only spend 1 hour of time not much
Once this is done the next step is to understand better with data modeling , I have fair bit of understanding of concurrency and isolation level as I haved read earlier, it is not new to me
But the data modeling is important stuff. so focus on that my end of september your goal should be to finish the data modeling part as well.

# Learn later

What is heap only tuples

- Uber H3 : https://www.uber.com/us/en/blog/h3/
- H3: https://github.com/uber/h3

## F1DB SQL practice exercises (SDE2 level, medium–hard)

Dataset: https://github.com/f1db/f1db (use the PostgreSQL dump — SQLite lacks `ROLLUP`/`CUBE`).
Tables used: `race`, `race_result`, `qualifying_result`, `driver`, `constructor`, `circuit`, `season_driver_standing`, `pit_stop`. Verify names against the schema.

Rules: attempt first without running, state the plan in one sentence ("group by X, filter Y, rank by Z"), then sanity-check results against known F1 facts.

### Level 1 — GROUP BY / HAVING

- [ ] **1. Dominant constructors:** Constructors that won more than 50% of races in a season (season, wins, total races, win %). _Hint:_ races per season and wins per constructor-season as separate aggregates, then join.
- [ ] **2. Consistent finishers:** Drivers with ≥ 50 starts whose average finishing position (finished races only) is under 6. _Hint:_ which condition goes in `WHERE` vs `HAVING`?
- [ ] **3. Home heroes:** Drivers who won their home Grand Prix (driver nationality = circuit country), with count.

### Level 2 — ROLLUP / CUBE

- [ ] **4. Wins hierarchy:** 2010–2020 wins by constructor → driver with constructor subtotals and grand total. Label subtotals `'ALL DRIVERS'`. _Hint:_ `ROLLUP` + `GROUPING()` instead of relying on NULL.
- [ ] **5. Podium cube:** Podiums by (decade, constructor country) with all subtotal combinations. _Hint:_ `CUBE`, decade = `(year / 10) * 10`. Bonus: emulate with `UNION ALL`.

### Level 3 — INTERSECT / EXCEPT

- [ ] **6. Pole but never a win:** Drivers with ≥ 1 pole position and zero race wins.
- [ ] **7. Three-team winners:** Drivers who won for ≥ 3 different constructors. Solve with `GROUP BY/HAVING`, then with an `INTERSECT`-style approach; compare.
- [ ] **8. Circuit orphans:** Circuits that hosted races only before 2000, and circuits only after 2000 — one result with a label column.

### Level 4 — CTEs

- [ ] **9. Championship margin:** Per season: champion, runner-up, points gap. Sort by smallest gap.
- [ ] **10. Teammate head-to-head:** For each season, pair teammates (same constructor) and count races each finished ahead of the other (both finished). _Hint:_ self-join `race_result` on `race_id, constructor_id` with `a.driver_id < b.driver_id`.
- [ ] **11. Recursive season gaps (hard):** Recursive CTE generating 1950 → current year; find years a given driver (e.g. `'fernando-alonso'`) was absent between their first and last season.

### Level 5 — Window functions

- [ ] **12. Win streaks (classic hard):** Longest consecutive race-win streak per driver; top 10 with start/end race. _Hint:_ gaps and islands — `ROW_NUMBER()` over all races minus `ROW_NUMBER()` over the driver's wins. Sanity check: Verstappen 10 (2023).
- [ ] **13. Points progression:** 2021 season, per round: running totals of Verstappen and Hamilton side by side plus the gap. _Hint:_ `SUM() OVER (PARTITION BY driver ORDER BY round)`, then pivot with `CASE`.
- [ ] **14. Position gainers:** Per race, the driver gaining the most places grid → finish; tie-break by best finish. _Hint:_ `ROW_NUMBER()` / `RANK()` partitioned by race.
- [ ] **15. Rolling form:** Per driver, 5-race rolling average finish; flag races where it improved by ≥ 3 vs previous. _Hint:_ `AVG() OVER (ROWS BETWEEN 4 PRECEDING AND CURRENT ROW)` then `LAG()`.
- [ ] **16. First-win age (combine everything):** For each race winner: age at first win, starts before it, and `PERCENT_RANK` by age among winners. Show youngest 10.

### Reflection after each window problem

Could this be solved without a window function? How painful would it be? What is the grain at each stage?

Database modeling

- what are the top 20% I need to cover in data modeling section
- Data base normalization: 1NF : should not contain duplicate keyed column data,all the column should not be compound like array etc.
- 2NF: Non key attribute should not have partial dependency on the keyed attributes
- 3NF : Non key attribute should not have transitive dependency on other non key attributes
- BCNF : if X->Y if Y attribute let's say empolyee name depends on employee id, the X should always be super or candidate key

My idea: Always think is a set of attribute can exist outside of the table we are trying to normalize. Is there any set of attribute creating duplicate entries. Any set of attribute has compund data types seggregate it.



Transaction and Isolation levels (My Learning)
### Isolation level
Postgres Isolation Levels
The 3 real levels
Postgres accepts all 4 SQL-standard names but implements only 3. READ UNCOMMITTED = READ COMMITTED. Dirty reads never happen (MVCC).
Default = READ COMMITTED.
Level
Snapshot taken
Allows
On same-row write conflict
Read Committed
At the start of every statement
Non-repeatable reads, phantoms, lost updates (app-level read-modify-write)
Waits, then re-checks WHERE on the new row version (EvalPlanQual). Updates if it still matches, else skips
Repeatable Read
At the first query of the txn (NOT at BEGIN)
Write skew only. Phantoms are prevented (stricter than the SQL standard; this is snapshot isolation)
Waits; if the other commits → 40001 could not serialize access due to concurrent update
Serializable
Same as RR
Nothing (true serializability)
SSI detects dangerous rw-dependency cycles → 40001

Key gotchas
RR snapshot is taken at the first statement, not BEGIN. BEGIN, wait 10s, SELECT → you see commits from those 10s.
UPDATE ... SET bal = bal - 10 WHERE id=1 AND bal >= 10 is safe in Read Committed because of the WHERE re-check. App-side SELECT bal → compute → UPDATE SET bal = 20 is NOT safe (lost update / overdraft).
Write skew (doctors on call): each txn checks "≥2 on call", each takes itself off a different row → 0 on call. RR lets it through (no same-row conflict). Lowest level that prevents it: Serializable.
Postgres never retries for you. On 40001 (or deadlock 40P01), retry the whole transaction, because earlier reads drove decisions. Retry logic usually handles the whole SQLSTATE class 40.
How Serializable works (SSI)
Serializable Snapshot Isolation = MVCC snapshot reads + SIRead (predicate) locks that track what each txn read. They never block; they're bookkeeping.
Optimistic: detects dangerous patterns at statement or commit time and aborts one txn. Can have false positives.
Readers still don't block writers.
READ ONLY DEFERRABLE
BEGIN ISOLATION LEVEL SERIALIZABLE READ ONLY DEFERRABLE;
Even a read-only txn can complete a serialization cycle (receipts/batch example: T1 inserts into batch X, T2 closes batch X, T3 report sees batch closed but misses T1's receipt → cycle T1→T2→T3→T1).
DEFERRABLE: at the first query it waits until all concurrent serializable read-write txns finish and the snapshot is "safe" (retakes it if unsafe). After that: can never fail with 40001, takes no SIRead locks.
Cost = possible wait at start. Use for long reports / pg_dump --serializable-deferrable. Only has an effect with SERIALIZABLE + READ ONLY.
Backups and isolation
Plain pg_dump uses Repeatable Read: consistent, never waits, never fails. DEFERRABLE is opt-in.
DEFERRABLE only waits for serializable writers that are in flight at that moment. An app on Read Committed → no wait at all.
Real DR on a hot DB = physical backups (pg_basebackup + WAL archiving / PITR, pgBackRest/Barman). No SQL transactions involved. pg_dump = logical export (migrations, single tables, major-version moves).
FOR UPDATE vs Serializable (interview Q5)
FOR UPDATE = pessimistic (lock first, others wait). Serializable = optimistic (run, detect, abort + retry).
High contention → pessimistic (avoid a retry storm). Low contention / races hard to spot → Serializable.
FOR UPDATE only locks rows that exist. It can't stop phantoms: room booking SELECT ... WHERE room=5 AND slot='3pm' FOR UPDATE returns 0 rows → nothing locked → double booking. Fixes: Serializable, a constraint (UNIQUE(room, slot) / EXCLUDE USING gist; the strongest option), or lock an always-existing parent row (rooms row).
With FOR UPDATE you must find every race yourself; Serializable makes every txn safe at the cost of retries plus overhead.
App-level "optimistic locking" in interviews usually means a version column: UPDATE ... SET version = version+1 WHERE id=? AND version=? → 0 rows = conflict, retry. Works under Read Committed.
Interview line: "FOR UPDATE is pessimistic and only locks existing rows, so it can't stop phantoms like double booking. Serializable is optimistic and catches those via predicate tracking, at the cost of retries. High contention → pessimistic; low contention or hard-to-spot races → Serializable; where possible, a constraint."

Claude's Ingest Note
Summary: Postgres has 3 effective isolation levels. RR is snapshot isolation (prevents phantoms, allows write skew), Serializable is SSI (optimistic, needs retries), and DEFERRABLE gives long read-only txns failure-free safe snapshots. Potential links: [[2026-10-25-postgres-locks]], systems-study (The Art of PostgreSQL), DDIA ch. 7 (Transactions) Suggested next step: reproduce write skew + DEFERRABLE wait with two psql sessions

### Postgres locks
# Postgres Locks: Interview + Production Cheat Sheet

## MVCC still uses locks

MVCC only removes **reader ↔ writer** blocking (a `SELECT` reads an old version; a writer doesn't wait for readers). Still locked:

- **Row locks:** writers block writers on the same row.
- **Table locks:** every statement takes one.
- **SIRead locks** (Serializable only): never block, just bookkeeping.
- **Internal LWLocks / buffer pins:** microseconds; visible as wait events in `pg_stat_activity`.

Row locks are **NOT** kept in the lock table. The locker's xid is stamped in the row's `xmax`, and a waiter waits on that transaction ID lock. So you can lock millions of rows with no lock-memory issue. See waiters via `pg_locks WHERE NOT granted`.

## Table-level locks (the 5 that matter)

| Lock | Taken by | Blocks |
|---|---|---|
| `ACCESS SHARE` | `SELECT` | only `ACCESS EXCLUSIVE` |
| `ROW EXCLUSIVE` | `INSERT` / `UPDATE` / `DELETE` | `SHARE` and heavier (i.e. `CREATE INDEX`) |
| `SHARE UPDATE EXCLUSIVE` | `VACUUM`, `ANALYZE`, `CREATE INDEX CONCURRENTLY`, `VALIDATE CONSTRAINT` | itself + heavier; not reads/writes |
| `SHARE` | `CREATE INDEX` (non-concurrent) | writes (not reads) |
| `ACCESS EXCLUSIVE` | `DROP`, `TRUNCATE`, most `ALTER TABLE`, `VACUUM FULL`, `CLUSTER` | everything, incl. `SELECT` |

- Table locks are held until **transaction end**, not statement end.
- `ACCESS SHARE` exists so nobody drops or alters the table mid-read.

## Row-level locks

| Lock | When |
|---|---|
| `FOR UPDATE` | `SELECT ... FOR UPDATE`, `DELETE`, `UPDATE` that changes key columns |
| `FOR NO KEY UPDATE` | normal `UPDATE` that doesn't touch PK/unique key |
| `FOR SHARE` | `SELECT ... FOR SHARE` |
| `FOR KEY SHARE` | FK check on the parent row when inserting a child |

- `FOR KEY SHARE` conflicts only with `FOR UPDATE`, so a child insert doesn't block a non-key `UPDATE` of the parent.
- Modifiers: `NOWAIT` (error immediately), `SKIP LOCKED` (skip locked rows → job queues).

## Advisory locks

- `pg_try_advisory_lock(42)`: app-defined mutex (single-instance cron, one migration at a time).
- `pg_advisory_xact_lock` releases at txn end; the session variant must be unlocked manually.
- Avoid session advisory locks with PgBouncer transaction pooling.

## Deadlocks

- After waiting `deadlock_timeout` (default 1s), Postgres **checks for a cycle** (it is not a timeout) and aborts one txn with `40P01`.
- The victim is not guaranteed → retry on both sides, and retry the **whole** txn.
- **Real fix = consistent lock ordering; retry is only handling.**

```sql
SELECT * FROM accounts WHERE id IN (:from, :to) ORDER BY id FOR UPDATE;
UPDATE accounts SET bal = bal - :amt WHERE id = :from;
UPDATE accounts SET bal = bal + :amt WHERE id = :to;
```

- Without `FOR UPDATE`: plain `UPDATE`s lock in code order → deadlock possible → run the `UPDATE`s in id order in app code.
- Read-then-write in app without `FOR UPDATE` → **lost update / overdraft (silent!)**. Fix: `FOR UPDATE`, or an atomic `UPDATE ... SET bal = bal - :amt WHERE id = ? AND bal >= :amt` + check rows affected.
- Keep txns short; no network/API calls inside a txn.

## Production scenarios

### Migration took the app down
A long query or `idle in transaction` session holds `ACCESS SHARE` → `ALTER TABLE` **queues** waiting for `ACCESS EXCLUSIVE` (it does NOT hold it) → new `SELECT`s queue behind the pending request.

**Fix:** `SET lock_timeout = '3s'` + retry with backoff; check `pg_stat_activity` first; set `idle_in_transaction_session_timeout`.

### Index build froze writes
Use `CREATE INDEX CONCURRENTLY` (`SHARE UPDATE EXCLUSIVE`).
- Two table scans, slower, waits for in-flight txns, can't run inside a txn block.
- On failure it leaves an **INVALID** index (not "partial"!). Spot it with `\d table`, then `DROP INDEX CONCURRENTLY` + retry.

### Column add / type change
- PG11+ `ADD COLUMN ... DEFAULT <constant>` = metadata only (brief `ACCESS EXCLUSIVE`).
- A volatile default (`random()`) or type change = **full table rewrite under lock**.

### Adding constraints
`ADD CONSTRAINT ... NOT VALID` (instant) then `VALIDATE CONSTRAINT` (scans, doesn't block writes).

### Hot row
`stock = stock - 1` on one product during a sale: all writers queue on one row lock.
**Fix:** sharded counters, batching, queue.

### Job queue
Workers all lock the same first row → serialized (on release, Read Committed re-checks `WHERE` → status not pending anymore).
**Fix:** `FOR UPDATE SKIP LOCKED` + partial index `ON jobs(id) WHERE status = 'pending'`.

- **Design A:** keep the txn open while processing → crash = rollback = job back to pending automatically; but long open txn (bloat).
- **Design B (common):** claim + commit fast:

```sql
UPDATE jobs SET status = 'running', locked_at = now(), worker = :me
WHERE id = (SELECT id FROM jobs WHERE status = 'pending'
            ORDER BY id LIMIT 1 FOR UPDATE SKIP LOCKED)
RETURNING *;
```

- Crash → stuck in `running` → reaper requeues `running AND locked_at < now() - interval '10 min'`; heartbeat for long jobs.
- Both = **at-least-once** → jobs must be idempotent.

### idle in transaction
Holds locks **AND** pins the xmin horizon → `VACUUM` can't clean → bloat. Set `idle_in_transaction_session_timeout`.

### FK column without index
Every parent `DELETE` scans the child table. Postgres doesn't auto-index FK columns. **Index them.**

## Debugging

```sql
SELECT pid, pg_blocking_pids(pid) AS blocked_by, state,
       now() - xact_start AS txn_age, left(query, 60)
FROM pg_stat_activity
WHERE cardinality(pg_blocking_pids(pid)) > 0;
```

- **Kill:** `pg_cancel_backend(pid)` → if stuck, `pg_terminate_backend(pid)`.
- **Settings:** `lock_timeout`, `statement_timeout`, `idle_in_transaction_session_timeout`, `deadlock_timeout`, `log_lock_waits = on`.

## psql repros to try

**ALTER pile-up**
1. A: `BEGIN; SELECT * FROM t LIMIT 1;` (no commit)
2. B: `ALTER TABLE t ADD COLUMN x int;` → hangs
3. C: `SELECT * FROM t;` → ALSO hangs
4. A: `COMMIT;` → frees all

**Row lock wait**
1. A: `BEGIN; UPDATE t SET v = 1 WHERE id = 1;`
2. B: same `UPDATE` → hangs
3. C: `SELECT * FROM pg_locks WHERE NOT granted;`

## My mock-interview results (2026-10-25)

| Q | Score | Gap |
|---|---|---|
| CREATE INDEX on a big table | 8.5 | Say "INVALID index", not "partial" |
| ALTER took the app down | 7 | ALTER was queued, not holding the lock; add prevention |
| Transfer deadlock | 6 | Retry = handling; the real fix is lock ordering |
| Job queue workers stuck | 6 | Explain why it was stuck + crash handling + idempotency |
| FOR UPDATE vs Serializable | 7 | FOR UPDATE can't stop phantoms |

**Pattern:** concepts right, answers incomplete. Always answer **what happened → why → fix → prevention / trade-off**.

---

## Claude's Ingest Note

- **Summary:** MVCC removes only reader-writer blocking. Table locks (especially `ACCESS EXCLUSIVE` queueing), row locks, deadlock ordering and `SKIP LOCKED` queues are the production-critical parts.
- **Potential links:** [[2026-10-25-postgres-isolation-levels]], systems-study (The Art of PostgreSQL), DDIA ch. 7
- **Suggested next step:** run the psql repros; redo the 5 interview Qs using the 4-part answer format