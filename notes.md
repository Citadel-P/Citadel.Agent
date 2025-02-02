
*  Build the image: `docker build --platform=linux/amd64 -t citadel.agent.v1 .`
	* Run the image:  `docker run -d -p 9000:9000 -v "/var/run/docker.sock:/var/run/docker.sock" --name citadel.agent.v1 citadel.agent.v1`