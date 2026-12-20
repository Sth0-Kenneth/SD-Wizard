CREATE TABLE IF NOT EXISTS sessions (
    token_hash CHAR(64) CHARACTER SET ascii PRIMARY KEY,
    user_id BIGINT UNSIGNED NOT NULL,
    expires_at DATETIME NOT NULL,
    FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
    INDEX (expires_at)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS tickets (
    ticket_hash CHAR(64) CHARACTER SET ascii PRIMARY KEY,
    session_hash CHAR(64) CHARACTER SET ascii NOT NULL,
    expires_at DATETIME NOT NULL,
    FOREIGN KEY (session_hash) REFERENCES sessions(token_hash) ON DELETE CASCADE,
    INDEX (expires_at)
) ENGINE=InnoDB;
