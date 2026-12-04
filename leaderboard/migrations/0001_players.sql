CREATE TABLE players (
    id INTEGER PRIMARY KEY,
    token_hash TEXT NOT NULL UNIQUE,
    nickname TEXT NOT NULL,
    best INTEGER CHECK (best BETWEEN 0 AND 2147483647)
);
CREATE INDEX players_ranking ON players(best DESC, id DESC) WHERE best IS NOT NULL;
