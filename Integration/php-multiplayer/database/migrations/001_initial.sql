CREATE TABLE IF NOT EXISTS users (
    id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    display_name VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS matches (
    id BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    game_type VARCHAR(32) NOT NULL,
    rules_version VARCHAR(32) NOT NULL,
    status VARCHAR(32) NOT NULL,
    state_version BIGINT UNSIGNED NOT NULL DEFAULT 0,
    state_json JSON NULL,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    finished_at TIMESTAMP NULL,
    INDEX idx_matches_status (status)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS match_players (
    match_id BIGINT UNSIGNED NOT NULL,
    user_id BIGINT UNSIGNED NOT NULL,
    seat_number SMALLINT UNSIGNED NOT NULL,
    result VARCHAR(32) NULL,
    PRIMARY KEY (match_id, user_id),
    UNIQUE KEY unique_match_seat (match_id, seat_number),
    FOREIGN KEY (match_id) REFERENCES matches(id),
    FOREIGN KEY (user_id) REFERENCES users(id)
) ENGINE=InnoDB;
