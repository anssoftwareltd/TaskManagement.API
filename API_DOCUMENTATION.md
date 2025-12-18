# Task Management API Documentation

## Base URLs

**Development:**
- HTTPS: `https://localhost:7190`
- HTTP: `http://localhost:5084`
- IIS Express: `http://localhost:16350` (HTTP) or `https://localhost:44326` (HTTPS)

**Swagger UI:** Available at `/swagger` when running in Development mode

---

## Authentication

All endpoints except `/api/Auth/*` require JWT Bearer token authentication.

**Header Format:**
```
Authorization: Bearer <jwt_token>
```

---

## API Endpoints

### 1. Authentication Endpoints (No Auth Required)

#### Register New User
- **URL:** `POST /api/Auth/register`
- **Auth:** None
- **Request Body:**
```json
{
  "FirstName": "string",
  "LastName": "string",
  "Email": "string",
  "PhoneNumber": "string",
  "Password": "string",
  "IsAdmin": boolean
}
```
- **Success Response (200):**
```json
{
  "Id": int,
  "FirstName": "string",
  "LastName": "string",
  "Email": "string",
  "PhoneNumber": "string",
  "Role": "string",
  "Token": "string",
  "CreatedDate": "datetime"
}
```
- **Error Response (400):** `{ "message": "error message" }`

#### Login
- **URL:** `POST /api/Auth/login`
- **Auth:** None
- **Request Body:**
```json
{
  "Email": "string",
  "Password": "string"
}
```
- **Success Response (200):**
```json
{
  "Id": int,
  "FirstName": "string",
  "LastName": "string",
  "Email": "string",
  "PhoneNumber": "string",
  "Role": "string",
  "Token": "string",
  "CreatedDate": "datetime"
}
```
- **Error Response (401):** `{ "message": "Invalid credentials" }`

---

### 2. Tasks Endpoints (Requires Authentication)

#### Get Task by ID
- **URL:** `GET /api/Tasks/{id}`
- **Auth:** Bearer Token
- **Parameters:** `id` (path parameter, integer)
- **Success Response (200):**
```json
{
  "Id": int,
  "Name": "string",
  "Description": "string",
  "TypeId": int,
  "TypeName": "string",
  "StatusId": int,
  "StatusName": "string",
  "PriorityId": int,
  "PriorityName": "string",
  "CreatedBy": int,
  "CreatedByName": "string",
  "AssignedTo": int,
  "AssignedToName": "string",
  "DueDate": "datetime",
  "CreatedOn": "datetime",
  "ModifiedOn": "datetime",
  "CompletedDate": "datetime"
}
```
- **Error Response (404):** `{ "message": "Task with id {id} not found or unauthorized" }`
- **Notes:** Users can only access their own tasks (created by or assigned to them). Admins can access all tasks.

#### Create Task
- **URL:** `POST /api/Tasks`
- **Auth:** Bearer Token
- **Request Body:**
```json
{
  "Name": "string",
  "Description": "string",
  "TypeId": int,
  "StatusId": int,
  "PriorityId": int,
  "AssignedTo": int (optional),
  "DueDate": "datetime" (optional)
}
```
- **Success Response (201):** Returns TaskDto (see structure above)
- **Error Response (400):** `{ "message": "error message" }`

#### Update Task
- **URL:** `PUT /api/Tasks/{id}`
- **Auth:** Bearer Token
- **Parameters:** `id` (path parameter, integer)
- **Request Body:**
```json
{
  "Name": "string",
  "Description": "string",
  "TypeId": int,
  "StatusId": int,
  "PriorityId": int,
  "AssignedTo": int,
  "DueDate": "datetime" (optional)
}
```
- **Success Response (200):** Returns updated TaskDto
- **Error Response (404):** `{ "message": "Task with id {id} not found or unauthorized" }`
- **Notes:** Only task creator or Admin can update

#### Delete Task
- **URL:** `DELETE /api/Tasks/{id}`
- **Auth:** Bearer Token
- **Parameters:** `id` (path parameter, integer)
- **Success Response (204):** No Content
- **Error Response (404):** `{ "message": "Task with id {id} not found or unauthorized" }`
- **Notes:** Only task creator or Admin can delete

---

### 3. Users Endpoints (Admin Only)

All Users endpoints require `Admin` role.

#### Get All Users
- **URL:** `GET /api/Users`
- **Auth:** Bearer Token (Admin role required)
- **Success Response (200):** Array of UserDto objects

#### Get User by ID
- **URL:** `GET /api/Users/{id}`
- **Auth:** Bearer Token (Admin role required)
- **Parameters:** `id` (path parameter, integer)
- **Success Response (200):** UserDto object
- **Error Response (404):** `{ "message": "User with id {id} not found" }`

#### Create User
- **URL:** `POST /api/Users`
- **Auth:** Bearer Token (Admin role required)
- **Request Body:**
```json
{
  "FirstName": "string (max 50 chars)",
  "LastName": "string (max 50 chars)",
  "Email": "string (valid email, max 100 chars)",
  "PhoneNumber": "string (valid phone, max 20 chars)",
  "Password": "string (6-100 chars)",
  "Role": "Admin" or "User"
}
```
- **Success Response (201):** Returns created UserDto
- **Error Response (400):** `{ "message": "error message" }`

#### Update User
- **URL:** `PUT /api/Users/{id}`
- **Auth:** Bearer Token (Admin role required)
- **Parameters:** `id` (path parameter, integer)
- **Request Body:**
```json
{
  "FirstName": "string (max 50 chars)",
  "LastName": "string (max 50 chars)",
  "PhoneNumber": "string (valid phone, max 20 chars)",
  "Role": "Admin" or "User",
  "IsActive": boolean
}
```
- **Success Response (200):** Returns updated UserDto
- **Error Response (404):** `{ "message": "User with id {id} not found" }`

#### Delete User
- **URL:** `DELETE /api/Users/{id}`
- **Auth:** Bearer Token (Admin role required)
- **Parameters:** `id` (path parameter, integer)
- **Success Response (204):** No Content
- **Error Response (404):** `{ "message": "User with id {id} not found" }`

---

## Configuration Notes

1. **CORS:** Configured to allow all origins, methods, and headers
2. **JSON Serialization:** Uses PascalCase (preserves property names as-is)
3. **JWT Settings:** Configured via appsettings.json with Issuer, Audience, and Key
4. **Database:** SQL Server with Entity Framework Core
5. **Error Responses:** Consistent format with `{ "message": "error description" }`

---

## Integration Checklist

- Store JWT token from login/register response
- Include `Authorization: Bearer <token>` header in all authenticated requests
- Handle 401 (Unauthorized) responses by redirecting to login
- Handle 403 (Forbidden) responses for insufficient permissions
- All datetime fields are in UTC
