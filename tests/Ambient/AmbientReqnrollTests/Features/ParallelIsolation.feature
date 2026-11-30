Feature: Parallel isolation of the ambient asserter
  Scenarios run in parallel and continue on other threads after an await. The ambient asserter must stay with
  its scenario across steps and be the one the scenario container injects.

Scenario Outline: The ambient asserter stays with its scenario
	When scenario <id> records its own soft failure through the ambient asserter
	And the scenario yields across awaits
	Then the ambient asserter holds only the soft failure of scenario <id>

Examples:
	| id |
	| 1  |
	| 2  |
	| 3  |
	| 4  |
	| 5  |
	| 6  |
	| 7  |
	| 8  |
	| 9  |
	| 10 |
	| 11 |
	| 12 |
	| 13 |
	| 14 |
	| 15 |
	| 16 |
	| 17 |
	| 18 |
	| 19 |
	| 20 |
	| 21 |
	| 22 |
	| 23 |
	| 24 |
	| 25 |
	| 26 |
	| 27 |
	| 28 |
	| 29 |
	| 30 |
	| 31 |
	| 32 |
	| 33 |
	| 34 |
	| 35 |
	| 36 |
	| 37 |
	| 38 |
	| 39 |
	| 40 |
