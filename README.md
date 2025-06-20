<h1 align="center">This project is based on the LG-SVL Simulator</h1>
<!-- 
<div align="center">
<a href="https://github.com/lgsvl/simulator/releases/latest">
<img src="https://img.shields.io/github/release-pre/lgsvl/simulator.svg" alt="Github release" /></a>
<a href="">
<img src="https://img.shields.io/github/downloads/lgsvl/simulator/total.svg" alt="Release downloads" /></a>
</div>
<div align="center">
  <h4>
    <a href="https://svlsimulator.com" style="text-decoration: none">
    Website</a>
    <span> | </span>
    <a href="https://svlsimulator.com/docs" style="text-decoration: none">
    Documentation</a>
    <span> | </span>
    <a href="https://github.com/lgsvl/simulator/releases/latest" style="text-decoration: none">
    Download</a>
  </h4>
</div> -->

## Main Goal

This project aimed at one thing a less computationally expensive simulator for autonoumous navigation research

### Short Term Goals
- [x] Remove dependency on WISE 
- [x] Add Approach to adding new assets
- [x] Migrate to more recent Unity Version
- [ ] Update Python API 
- [ ] Add HD Maps - Indoors + Outdoors
- [ ] Add New Robots + Vehicles


<!-- Check out our latest [news](https://www.svlsimulator.com/news/) and subscribe to our [mailing list](http://eepurl.com/htlRjH) to get the latest updates. -->


## Paper
All credits to the original creators ,if you find this project helpful cite their research paper:
[LGSVL Simulator: A High Fidelity Simulator for Autonomous Driving](https://arxiv.org/pdf/2005.03778)

```
@article{rong2020lgsvl,
  title={LGSVL Simulator: A High Fidelity Simulator for Autonomous Driving},
  author={Rong, Guodong and Shin, Byung Hyun and Tabatabaee, Hadi and Lu, Qiang and Lemke, Steve and Mo{\v{z}}eiko, M{\=a}rti{\c{n}}{\v{s}} and Boise, Eric and Uhm, Geehoon and Gerow, Mark and Mehta, Shalin and others},
  journal={arXiv preprint arXiv:2005.03778},
  year={2020}
}
```


## Getting Started
Things to note:
  - Use Unity 6000.0
  - Download and extract [Assets.zip](https://mega.nz/file/zNoyiDSL#sy7UspQ03ev2uD9ryne4CtpHGGUjo1KrNunTiIkpcSE) to the assets directory
  - Download and extract [Auxillairy.zip](https://mega.nz/file/fE5XFLBb#TfWIzhC7YaqVCATuaVJzP70b92Yc8MSoNIZ4Epl5B3A) to the root directory
Special thanks to the authors of [SORA_SVL](https://github.com/YuqiHuai/SORA-SVL)
  <!-- - Download the original assets from [here](https://drive.google.com/drive/folders/10KX_VKcahLyV40mGoUWhrfjtE02IqOuq). 
  
  - Create a folder name '~BaseAssets' and place all the files you downloaded and extracted here -->

### Running Unity 2020.3f1 on linux
This an issue I faced oon running Unity 2020.3f1 on linux,where I had two blank error.
Assuming you have unity hub and Unity 2020.3f1 installed. To fix this issue,
  - cd /usr/share/applications
  - sudo nano unityhub.desktop
  - Replace the 'Exec' field as follows `Exec=env DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 /opt/unityhub/unityhub %U`


This project is not tested and not ready for production but very helpful documentation can be found here [documentation website](https://race.ossdc.org/docs/archive/2020.03).

Running the simulator with reasonable performance and frame rate (for perception related tasks) requires a high performance desktop. Below is the recommended system for running the simulator at high quality. We are currently working on performance improvements for a better experience. 

**Recommended system:**

- 4 GHz Quad Core CPU
- Nvidia GTX 1080, 8GB GPU memory
- Windows 10 64 Bit

The easiest way to get started with running the simulator is to download their [latest release](https://github.com/lgsvl/simulator/releases/latest) and run as a standalone executable.

Currently, running the simulator in Windows yields better performance than running on Linux. 
### Downloading and starting simulator

1. Download the latest release of the SVL Simulator for your supported operating system (Windows or Linux) here
2. Unzip the downloaded folder and run the executable.

See the full installation guide [here](https://race.ossdc.org/docs/archive/2020.03).

### Building and running from source

If you would like to customize the simulator, build simulation content, or access specific features available in [Developer Mode](https://race.ossdc.org/docs/archive/2020.03), you can clone the project with Unity Editor, and build the project from source.

Check out our instructions for getting started with building from source [here](https://race.ossdc.org/docs/archive/2020.03).
**Note:** Please checkout the "release-*" branches or release tags for stable (ready features) and "master" branch for unstable (preview of work in progress).


## Contact
Please feel free to provide feedback or ask questions by creating a Github issue. For inquiries about collaboration, please email us at [kojogyaase@gmail.com](mailto:kojogyaase@gmail.com).


## Copyright and License
This software contains code licensed as described in LICENSE from the parent repo
