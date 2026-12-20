FROM php:8.4.29-fpm-bookworm

RUN apt-get update \
    && apt-get install -y --no-install-recommends git unzip \
    && docker-php-ext-install pdo_mysql pcntl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=composer:2 /usr/bin/composer /usr/local/bin/composer

WORKDIR /app
COPY composer.* /app/
RUN composer install --no-dev --prefer-dist --no-interaction \
    --no-autoloader
COPY . /app
RUN composer dump-autoload --no-dev --optimize

CMD ["php-fpm"]
