CREATE TABLE IF NOT EXISTS match_actions (
    id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    match_id BIGINT UNSIGNED NOT NULL,
    user_id BIGINT UNSIGNED NOT NULL,
    request_id VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    request_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    state_version BIGINT UNSIGNED NOT NULL,
    receipt_json JSON NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY unique_player_request (match_id, user_id, request_id),
    UNIQUE KEY unique_match_version (match_id, state_version),
    FOREIGN KEY (match_id, user_id) REFERENCES match_players(match_id, user_id)
) ENGINE=InnoDB;
