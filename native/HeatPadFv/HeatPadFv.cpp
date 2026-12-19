// A small C interface over the NVIDIA FrameView SDK: it reads the CPU package temperature.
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
    FvMetricType metric = eCPUPkgTemp;
    status = FvSDK_EnableMetrics(g_session, &metric, 1);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    status = FvSDK_StartSession(g_session);
    // A session of another client can run already: the service then also gives the data to this session.
    return status == FV_SDK_SESSION_IN_PROGRESS ? FV_SUCCESS : status;
}

extern "C" __declspec(dllexport) int __cdecl HeatPadFv_ReadCpuPackageTemperature(double* celsius)
{
    if (g_session == nullptr || celsius == nullptr)
    {
        return FV_INVALID_SESSION;
    }
    FvSDK_SampleData(g_session, FVSDK_SAMPLEDATA_DONOTWAIT);
    Samples samples;
    samples.type = eCPUPkgTemp;
    samples.mData = nullptr;
    // The first call gives the number of samples since the last call.
    FvSDK_ReadData(g_session, &samples, 1);
    if (samples.mNumSamples == 0)
    {
        return FV_NO_DATA;
    }
    std::vector<CPUPkgTemp> data(samples.mNumSamples);
    samples.mData = data.data();
    FvStatus status = FvSDK_ReadData(g_session, &samples, 1);
    if (status != FV_SUCCESS)
    {
        return status;
    }
    size_t count = samples.mNumSamples < data.size() ? samples.mNumSamples : data.size();
    if (count == 0)
    {
        return FV_NO_DATA;
    }
    *celsius = data[count - 1].mCPUPkgTemp;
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
