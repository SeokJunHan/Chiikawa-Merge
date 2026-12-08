ALTER TABLE players ADD COLUMN submit_count INTEGER NOT NULL DEFAULT 0;
ALTER TABLE players ADD COLUMN score_key TEXT;

CREATE TABLE score_submissions (
    player_id INTEGER NOT NULL REFERENCES players(id),
    submission_id TEXT NOT NULL,
    sequence INTEGER NOT NULL,
    score INTEGER NOT NULL CHECK (score BETWEEN 0 AND 2147483647),
    PRIMARY KEY (player_id, submission_id),
    UNIQUE (player_id, sequence)
);

CREATE TRIGGER record_score AFTER INSERT ON score_submissions BEGIN
    UPDATE players SET submit_count = NEW.sequence,
        best = max(coalesce(best, 0), NEW.score)
    WHERE id = NEW.player_id;
END;
