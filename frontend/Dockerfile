FROM node:22 AS build
WORKDIR /app
# Match the npm that wrote package-lock.json (npm 10 and 11 record optional peers differently).
RUN npm install -g npm@11.6.1
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM nginx:alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
