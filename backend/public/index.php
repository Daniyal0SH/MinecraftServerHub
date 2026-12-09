<?php
declare(strict_types=1);

header('Content-Type: application/json; charset=utf-8');
header('Access-Control-Allow-Origin: *');
header('Access-Control-Allow-Methods: GET, POST, OPTIONS');
header('Access-Control-Allow-Headers: Content-Type, Authorization');

if (($_SERVER['REQUEST_METHOD'] ?? 'GET') === 'OPTIONS') { http_response_code(204); exit; }

$backendRoot = dirname(__DIR__);
$envFile = $backendRoot . '/.env';
if (is_file($envFile)) {
    $vars = parse_ini_file($envFile, false, INI_SCANNER_RAW) ?: [];
    foreach ($vars as $key => $value) if (getenv((string)$key) === false) putenv($key . '=' . $value);
}

function env_value(string $name, string $default = ''): string { return (string)(getenv($name) !== false ? getenv($name) : $default); }
function respond(bool $success, string $message, mixed $data = null, int $status = 200): never {
    http_response_code($status);
    echo json_encode(['success' => $success, 'message' => $message, 'data' => $data], JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);
    exit;
}
function db(): PDO {
    static $pdo = null;
    if ($pdo instanceof PDO) return $pdo;
    $host = env_value('DB_HOST'); $name = env_value('DB_NAME'); $user = env_value('DB_USER'); $pass = env_value('DB_PASS');
    if ($host === '' || $name === '' || $user === '') respond(false, 'Database configuration is incomplete.', null, 500);
    try {
        $pdo = new PDO("mysql:host={$host};dbname={$name};charset=utf8mb4", $user, $pass, [
            PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
            PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC,
            PDO::ATTR_EMULATE_PREPARES => false,
        ]);
        return $pdo;
    } catch (Throwable $e) { error_log($e->getMessage()); respond(false, 'Database connection failed.', null, 503); }
}
function body_json(): array {
    $raw = file_get_contents('php://input');
    if (!$raw) return [];
    $decoded = json_decode($raw, true);
    return is_array($decoded) ? $decoded : [];
}
function b64url(string $value): string { return rtrim(strtr(base64_encode($value), '+/', '-_'), '='); }
function issue_token(array $user): string {
    $secret = env_value('JWT_SECRET');
    if (strlen($secret) < 32) respond(false, 'JWT_SECRET must be at least 32 characters.', null, 500);
    $header = b64url(json_encode(['alg' => 'HS256', 'typ' => 'JWT']));
    $payload = b64url(json_encode(['sub' => (int)$user['id'], 'role' => $user['role'], 'email' => $user['email'], 'iat' => time(), 'exp' => time() + 86400 * 14]));
    $signature = b64url(hash_hmac('sha256', $header . '.' . $payload, $secret, true));
    return $header . '.' . $payload . '.' . $signature;
}
function current_user(bool $required = true): ?array {
    $header = $_SERVER['HTTP_AUTHORIZATION'] ?? '';
    if (!preg_match('/Bearer\s+(.+)/i', $header, $match)) {
        if ($required) respond(false, 'Sign in is required.', null, 401);
        return null;
    }
    $parts = explode('.', trim($match[1]));
    if (count($parts) !== 3) respond(false, 'Invalid access token.', null, 401);
    [$h, $p, $s] = $parts;
    $expected = b64url(hash_hmac('sha256', $h . '.' . $p, env_value('JWT_SECRET'), true));
    if (!hash_equals($expected, $s)) respond(false, 'Invalid access token.', null, 401);
    $payload = json_decode(base64_decode(strtr($p, '-_', '+/')), true);
    if (!is_array($payload) || (int)($payload['exp'] ?? 0) < time()) respond(false, 'Access token expired.', null, 401);
    $stmt = db()->prepare('SELECT id,email,role,is_active FROM users WHERE id=? LIMIT 1');
    $stmt->execute([(int)$payload['sub']]);
    $user = $stmt->fetch();
    if (!$user || (int)$user['is_active'] !== 1) respond(false, 'Account is unavailable.', null, 403);
    return $user;
}
function require_moderator(): array {
    $user = current_user(true);
    if (!in_array($user['role'], ['admin', 'moderator'], true)) respond(false, 'Moderator permission required.', null, 403);
    return $user;
}
function route_path(): string {
    $path = parse_url($_SERVER['REQUEST_URI'] ?? '/', PHP_URL_PATH) ?: '/';
    $pos = strpos($path, '/api/v1');
    if ($pos !== false) $path = substr($path, $pos + strlen('/api/v1'));
    return '/' . trim($path, '/');
}
function allowed_extensions(string $type): array {
    return match ($type) {
        'schematic' => ['schem', 'schematic', 'litematic'],
        'resource_pack' => ['zip'],
        'mod' => ['jar'],
        'modpack' => ['zip', 'mrpack'],
        default => [],
    };
}
function public_server_row(array $row): array {
    return [
        'id' => (string)$row['id'], 'name' => $row['name'], 'host' => $row['host'], 'port' => (int)$row['port'],
        'edition' => $row['edition'], 'description' => $row['description'] ?? '', 'country' => $row['country'] ?? '',
        'version' => $row['version_hint'] ?? 'Unknown', 'isFeatured' => (bool)$row['is_featured'],
    ];
}
function public_resource_row(array $row): array {
    $base = rtrim(env_value('APP_BASE_URL'), '/');
    return [
        'id' => (string)$row['id'], 'title' => $row['title'], 'type' => $row['type'], 'description' => $row['description'] ?? '',
        'version' => $row['game_version'] ?? '', 'author' => $row['author_email'] ?? 'Community',
        'fileName' => $row['original_filename'], 'fileSize' => (int)$row['file_size'],
        'downloadUrl' => $base . '/api/v1/download/' . (int)$row['id'], 'createdAt' => date(DATE_ATOM, strtotime((string)$row['created_at'])),
    ];
}

$method = $_SERVER['REQUEST_METHOD'] ?? 'GET';
$route = route_path();

try {
    if ($method === 'GET' && $route === '/health') {
        db()->query('SELECT 1');
        respond(true, 'Minecraft Server Hub API is healthy.', ['version' => '0.2.0', 'database' => 'connected']);
    }

    if ($method === 'POST' && ($route === '/auth/register' || $route === '/auth/login')) {
        $data = body_json();
        $email = strtolower(trim((string)($data['email'] ?? '')));
        $password = (string)($data['password'] ?? '');
        if (!filter_var($email, FILTER_VALIDATE_EMAIL) || strlen($password) < 10) respond(false, 'Enter a valid email and a password of at least 10 characters.', null, 422);
        if ($route === '/auth/register') {
            $role = hash_equals(strtolower(env_value('ADMIN_BOOTSTRAP_EMAIL')), $email) ? 'admin' : 'user';
            try {
                $stmt = db()->prepare('INSERT INTO users (email,password_hash,role) VALUES (?,?,?)');
                $stmt->execute([$email, password_hash($password, PASSWORD_DEFAULT), $role]);
            } catch (PDOException $e) { respond(false, 'This email may already be registered.', null, 409); }
            $id = (int)db()->lastInsertId();
            $user = ['id' => $id, 'email' => $email, 'role' => $role];
        } else {
            $stmt = db()->prepare('SELECT id,email,password_hash,role,is_active FROM users WHERE email=? LIMIT 1');
            $stmt->execute([$email]); $user = $stmt->fetch();
            if (!$user || (int)$user['is_active'] !== 1 || !password_verify($password, $user['password_hash'])) respond(false, 'Email or password is incorrect.', null, 401);
        }
        respond(true, 'Signed in.', ['token' => issue_token($user), 'email' => $user['email'], 'role' => $user['role']]);
    }

    if ($method === 'GET' && $route === '/servers') {
        $stmt = db()->query("SELECT id,name,host,port,edition,description,country,version_hint,is_featured FROM servers WHERE status='approved' ORDER BY is_featured DESC, name ASC LIMIT 1000");
        respond(true, 'Approved server directory.', array_map('public_server_row', $stmt->fetchAll()));
    }

    if ($method === 'POST' && $route === '/servers') {
        $user = current_user(true); $data = body_json();
        $name = trim((string)($data['name'] ?? '')); $host = trim((string)($data['host'] ?? ''));
        $port = (int)($data['port'] ?? 25565); $edition = (string)($data['edition'] ?? 'Java');
        if ($name === '' || $host === '' || strlen($host) > 253 || $port < 1 || $port > 65535 || !in_array($edition, ['Java'], true)) respond(false, 'Invalid server details.', null, 422);
        $stmt = db()->prepare("INSERT INTO servers (name,host,port,edition,description,country,submitted_by,status) VALUES (?,?,?,?,?,?,?,'pending') ON DUPLICATE KEY UPDATE name=VALUES(name),description=VALUES(description),submitted_by=VALUES(submitted_by),status='pending'");
        $stmt->execute([$name, $host, $port, $edition, trim((string)($data['description'] ?? '')), trim((string)($data['country'] ?? '')), (int)$user['id']]);
        respond(true, 'Server suggestion submitted for review.', ['id' => (string)db()->lastInsertId()], 201);
    }

    if ($method === 'GET' && $route === '/resources') {
        $type = (string)($_GET['type'] ?? '');
        $allowed = ['schematic','resource_pack','mod','modpack'];
        if ($type !== '' && !in_array($type, $allowed, true)) respond(false, 'Unknown resource category.', null, 422);
        $sql = "SELECT r.id,r.title,r.type,r.description,r.game_version,r.original_filename,r.file_size,r.created_at,u.email AS author_email FROM resources r JOIN users u ON u.id=r.author_id WHERE r.status='approved'";
        $params = [];
        if ($type !== '') { $sql .= ' AND r.type=?'; $params[] = $type; }
        $sql .= ' ORDER BY r.created_at DESC LIMIT 500';
        $stmt = db()->prepare($sql); $stmt->execute($params);
        respond(true, 'Published resources.', array_map('public_resource_row', $stmt->fetchAll()));
    }

    if ($method === 'POST' && $route === '/resources') {
        $user = current_user(true);
        $title = trim((string)($_POST['title'] ?? '')); $type = (string)($_POST['type'] ?? '');
        $description = trim((string)($_POST['description'] ?? '')); $version = trim((string)($_POST['version'] ?? ''));
        if ($title === '' || strlen($title) > 180 || !in_array($type, ['schematic','resource_pack','mod','modpack'], true)) respond(false, 'Invalid resource details.', null, 422);
        if (!isset($_FILES['file']) || $_FILES['file']['error'] !== UPLOAD_ERR_OK) respond(false, 'Select a valid resource file.', null, 422);
        $file = $_FILES['file']; $max = (int)env_value('MAX_UPLOAD_BYTES', '262144000');
        if ((int)$file['size'] <= 0 || (int)$file['size'] > $max) respond(false, 'File size is outside the allowed limit.', null, 413);
        $original = basename((string)$file['name']);
        $extension = strtolower(pathinfo($original, PATHINFO_EXTENSION));
        if (!in_array($extension, allowed_extensions($type), true)) respond(false, 'File extension is not allowed for this category.', null, 422);
        $uploadDir = $backendRoot . '/storage/uploads';
        if (!is_dir($uploadDir) && !mkdir($uploadDir, 0750, true) && !is_dir($uploadDir)) respond(false, 'Upload storage is unavailable.', null, 500);
        $stored = bin2hex(random_bytes(24)) . '.' . $extension;
        if (!move_uploaded_file((string)$file['tmp_name'], $uploadDir . '/' . $stored)) respond(false, 'Could not save the uploaded file.', null, 500);
        $stmt = db()->prepare("INSERT INTO resources (title,type,description,game_version,original_filename,stored_filename,file_size,author_id,status) VALUES (?,?,?,?,?,?,?,?, 'pending')");
        $stmt->execute([$title,$type,$description,$version,$original,$stored,(int)$file['size'],(int)$user['id']]);
        respond(true, 'Resource submitted for moderator review.', ['id' => (string)db()->lastInsertId()], 201);
    }

    if ($method === 'GET' && preg_match('#^/download/(\d+)$#', $route, $m)) {
        $id = (int)$m[1];
        $stmt = db()->prepare("SELECT id,stored_filename,original_filename FROM resources WHERE id=? AND status='approved' LIMIT 1");
        $stmt->execute([$id]); $resource = $stmt->fetch();
        if (!$resource) respond(false, 'Resource not found.', null, 404);
        $path = $backendRoot . '/storage/uploads/' . basename($resource['stored_filename']);
        if (!is_file($path)) respond(false, 'Resource file is missing.', null, 404);
        db()->prepare('INSERT INTO resource_downloads (resource_id) VALUES (?)')->execute([$id]);
        db()->prepare('UPDATE resources SET downloads=downloads+1 WHERE id=?')->execute([$id]);
        header_remove('Content-Type');
        header('Content-Type: application/octet-stream');
        header('Content-Length: ' . filesize($path));
        header('Content-Disposition: attachment; filename="' . str_replace('"', '', basename($resource['original_filename'])) . '"');
        readfile($path); exit;
    }

    if ($method === 'POST' && preg_match('#^/admin/(resources|servers)/(\d+)/(approve|reject)$#', $route, $m)) {
        $moderator = require_moderator();
        $table = $m[1]; $id = (int)$m[2]; $action = $m[3];
        $status = $action === 'approve' ? 'approved' : 'rejected';
        $stmt = db()->prepare("UPDATE {$table} SET status=?, reviewed_at=NOW(), reviewed_by=? WHERE id=?");
        if ($table === 'servers') $stmt = db()->prepare('UPDATE servers SET status=?,updated_at=NOW() WHERE id=?');
        $stmt->execute($table === 'servers' ? [$status,$id] : [$status,(int)$moderator['id'],$id]);
        db()->prepare('INSERT INTO moderation_logs (moderator_id,item_type,item_id,action) VALUES (?,?,?,?)')->execute([(int)$moderator['id'], $table === 'servers' ? 'server' : 'resource', $id, $status]);
        respond(true, 'Moderation decision saved.', ['status' => $status]);
    }

    respond(false, 'Endpoint not found.', null, 404);
} catch (Throwable $e) {
    error_log($e->getMessage());
    respond(false, 'Unexpected server error. Check the server error log.', null, 500);
}
