-- Run once after the first deployment, connected to the CarbonAware database as the SQL admin
-- (Azure portal > the database > Query editor, signed in with your Entra account).
--
-- This gives each app the smallest permissions it needs. Replace the two names with the values printed
-- by the deployment (outputs webAppName and functionAppName).
--
-- Why this is a manual step: creating a database user needs an Entra administrator, and the template
-- cannot sign in as one. It is safe to run twice only if you drop the users first.

-- The website only reads forecasts and accuracy figures.
CREATE USER [REPLACE-WITH-WEB-APP-NAME] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [REPLACE-WITH-WEB-APP-NAME];

-- The scheduled function reads and writes forecasts. It cannot change the schema.
CREATE USER [REPLACE-WITH-FUNCTION-APP-NAME] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [REPLACE-WITH-FUNCTION-APP-NAME];
ALTER ROLE db_datawriter ADD MEMBER [REPLACE-WITH-FUNCTION-APP-NAME];
