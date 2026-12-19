// A small C interface over the NVIDIA FrameView SDK: it reads the CPU package temperature and the GPU temperature.
// It links FvSDK_x64.lib of the installed NVIDIA FrameView SDK and calls only the documented FvSDK functions.
#include <windows.h>
#include <vector>
#include "FvSDK.h"

static FvSession g_session = nullptr;

extern "C" __declspec(dllexport) int __cdecl HeatPadFv_Open(void)
{
    FvStatus status = FvSDK_Initialize();
    if (status != FV_SUCCESS)
    {
        return status;
    }
    status = FvSDK_CreateSession(&g_session);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    FvMetricType metrics[] = { eCPUPkgTemp, eGPUTemp };
    status = FvSDK_EnableMetrics(g_session, metrics, 2);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    status = FvSDK_StartSession(g_session);
    // A session of another client can run already: the service then also gives the data to this session.
    return status == FV_SDK_SESSION_IN_PROGRESS ? FV_SUCCESS : status;
}

// Copies the samples of one metric since the last call. Gives FV_NO_DATA if there is no sample.
template <typename T>
static int ReadSamples(FvMetricType type, std::vector<T>& data)
{
    Samples samples;
    samples.type = type;
    samples.mData = nullptr;
    // The first call gives the number of samples.
    FvSDK_ReadData(g_session, &samples, 1);
    if (samples.mNumSamples == 0)
    {
        return FV_NO_DATA;
    }
    data.assign(samples.mNumSamples, T());
    samples.mData = data.data();
    FvStatus status = FvSDK_ReadData(g_session, &samples, 1);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    if (samples.mNumSamples < data.size())
    {
        data.resize(samples.mNumSamples);
    }
    return data.empty() ? FV_NO_DATA : FV_SUCCESS;
}

// Takes a new snapshot of the data. Call it once before the Read functions of one update.
extern "C" __declspec(dllexport) int __cdecl HeatPadFv_Sample(void)
{
    if (g_session == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    return FvSDK_SampleData(g_session, FVSDK_SAMPLEDATA_DONOTWAIT);
}

extern "C" __declspec(dllexport) int __cdecl HeatPadFv_ReadCpuPackageTemperature(double* celsius)
{
    if (g_session == nullptr || celsius == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    std::vector<CPUPkgTemp> data;
    int status = ReadSamples(eCPUPkgTemp, data);
    if (status == FV_SUCCESS)
    {
        *celsius = data.back().mCPUPkgTemp;
    }
    return status;
}

// Gives the temperature of the hottest GPU: the last sample of each GPU index.
extern "C" __declspec(dllexport) int __cdecl HeatPadFv_ReadGpuTemperature(double* celsius)
{
    if (g_session == nullptr || celsius == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    std::vector<GPUTemp> data;
    int status = ReadSamples(eGPUTemp, data);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    std::vector<size_t> seen;
    bool found = false;
    double hottest = 0;
    for (auto it = data.rbegin(); it != data.rend(); ++it)
    {
        bool known = false;
        for (size_t index : seen)
        {
            known = known || index == it->mGPUIndex;
        }
        if (known)
        {
            continue;
        }
        seen.push_back(it->mGPUIndex);
        if (!found || it->mGPUTemp > hottest)
        {
            hottest = it->mGPUTemp;
            found = true;
        }
    }
    *celsius = hottest;
    return FV_SUCCESS;
}

extern "C" __declspec(dllexport) void __cdecl HeatPadFv_Close(void)
{
    if (g_session != nullptr)
    {
        FvSDK_StopSession(g_session);
        FvSDK_DestroySession(g_session);
        g_session = nullptr;
    }
    FvSDK_Shutdown();
}
