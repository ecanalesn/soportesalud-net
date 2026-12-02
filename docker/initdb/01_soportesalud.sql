-- Lo ejecuta el contenedor de Oracle la primera vez que arranca (ver docker-compose.yml).
-- Se conecta como el usuario de la aplicación e instala el esquema con los datos de demostración.
CONNECT soporte/soporte@//localhost:1521/FREEPDB1
@/opt/soportesalud/database/instalar.sql
