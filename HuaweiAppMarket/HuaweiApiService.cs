using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HuaweiAppMarket;

/// <summary>
/// 华为应用市场 API 服务
/// </summary>
public class HuaweiApiService
{
    private static readonly HttpClient _httpClient;

    static HuaweiApiService()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
            AutomaticDecompression = System.Net.DecompressionMethods.None // 手动处理解压
        };
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(30)
        };
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("host", "store-drcn.hispace.dbankcloud.com");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("accept", "application/json");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("user-agent", "HiSpace##15.1.1.300##HUAWEI##GRL-LX9");
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("accept-encoding", "gzip");
    }

    public async Task<AppInfo> QueryAppAsync(string appId, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        const string url = "https://store-drcn.hispace.dbankcloud.com/hwmarket/api/clientApi";

        progress?.Report("正在构建请求参数...");

        var cdcParams = JsonConvert.SerializeObject(new
        {
            shareIds = "90dae82efd5e4b00ae73673f01751c6a_com.android.mms",
            channelId = "share"
        }, Formatting.None);

        var uriParamsObj = new Dictionary<string, string>
        {
            ["callParam"] = "",
            ["callType"] = "SHARE",
            ["cdcParams"] = cdcParams,
            ["downloadParams"] = "",
            ["installType"] = ""
        };
        var uriParams = JsonConvert.SerializeObject(uriParamsObj, Formatting.None);

        var formData = new Dictionary<string, string>
        {
            ["adSwitch"] = "-1",
            ["advPlatform"] = "0",
            ["appid"] = appId,
            ["apsid"] = "1773313287048",
            ["arkMaxVersion"] = "2",
            ["arkMinVersion"] = "2",
            ["arkSupport"] = "1",
            ["brand"] = "HUAWEI",
            ["callType"] = "SHARE",
            ["callWay"] = "2",
            ["callerAppSigns"] = "[4e5de1191afe6d25449b933e4074740cbb7d36259695c54b9b6f9284dc8c93e3]",
            ["callerPkgName"] = "com.huawei.browser",
            ["channelId"] = "share",
            ["clientPackage"] = "com.huawei.appmarket",
            ["clientVersionCode"] = "150101300",
            ["cno"] = "4010001",
            ["code"] = "0200",
            ["contentPkg"] = "",
            ["deviceId"] = "D871443DC6D6FE0A2F8D6B328A6EC8D0D4892239702D2EE3BE7247F5DB96AA15",
            ["deviceIdRealType"] = "1",
            ["deviceIdType"] = "9",
            ["deviceSpecParams"] = "{\"abis\":\"arm64-v8a,armeabi-v7a,armeabi\",\"dccoVersion\":\"559aa9ed21461acd7e5da485113ec\",\"deviceFeatures\":\"U,P,1O,B,e,p,a,b,04,A,0S,0C,m,08,03,C,S,0G,1Q,q,1F,L,2,6,Y,Z,1P,0M,1G,2L,f,1,07,8,9,1H,O,H,1K,0E,W,x,0D,G,0R,0V,o,06,3,R,d,Q,n,y,T,i,r,u,l,4,0Q,N,M,01,09,V,7,5,g,s,c,F,t,0L,1N,k,00,z,w,K,0K,E,02,I,J,0U,j,D,h,05,0F,X,v,0q,0r,0s,0t,0e,com.huawei.hardware.sensor.posture,android.hardware.sensor.hinge_angle\",\"dpi\":460,\"glVersion\":\"OpenGL ES 3.2 B236.95f3eca3c57559aa9ed21461acd7e5da485113ec\",\"openglExts\":\"\",\"preferLan\":\"zh,en\",\"usesLibrary\":\"5,6,c,K,3G,3H,3I,4,L,i,1s,3O,I,R,3,H,3T,j,A,3U,3V,3W,3X,3Y,Q,Z,0U,9,T,h,g,2,3a,3b,3c,b,X,3d,J,V,3e,3g,a,S,W,Y,3h,3j,e,7,U,3k,d,0V,D,B,N,3m,C,f,3o,3q,x,libigs_client.so,com.huawei.gateway.medialibrary,libai_infra.so,libmodemlog.hisimodemtool.so,libai_fmk_graph_proto.so,libai_hidl_request_client.so,libai_mnt_client.so,com.huawei.gateway.settingsdata,libai_fmk_hcl_model_runtime.so,libdlliteclient_hnn_ms.huawei.so,liboh_nativewindow.z.so,libtrans_jni_v2.z.so,libai_fmk_memory_manager.so,com.huawei.gateway.contactsdata,libai_fmk_tensor.so,libdllite_train.huawei.so,libnative_drawing.z.so,libautotune.huawei.so,com.huawei.penkit.impl\"}",
            ["downloadFlag"] = "0",
            ["elderCareSwitch"] = "0",
            ["enhancedModeSwitch"] = "0",
            ["fid"] = "0",
            ["globalTrace"] = "null",
            ["gradeLevel"] = "0",
            ["gradeType"] = "",
            ["hardwareType"] = "0",
            ["harmonyInfo"] = "{\"arkMaxVersion\":0,\"arkMinVersion\":0,\"arkSupport\":1,\"harmonyApiLevel\":8,\"harmonyReleaseType\":\"Release\"}",
            ["isSupportPage"] = "1",
            ["manufacturer"] = "HUAWEI",
            ["maxResults"] = "25",
            ["method"] = "client.agdSecurityVerification",
            ["net"] = "1",
            ["oaid"] = "a5d9be24-afa8-47ca-830a-d8a1c29fc361",
            ["oaidTrack"] = "-2",
            ["originalDeeplink"] = $"hiapplink://com.huawei.appmarket?appId={appId}&channelId=share&callType=SHARE&shareIds=90dae82efd5e4b00ae73673f01751c6a_com.android.mms",
            ["osv"] = "12",
            ["outside"] = "0",
            ["recommendSwitch"] = "1",
            ["reqPageNum"] = "1",
            ["roamingTime"] = "0",
            ["runMode"] = "2",
            ["serviceType"] = "0",
            ["shellApkVer"] = "0",
            ["sid"] = "1773313433582",
            ["sign"] = "s9gs1090hs0000052000t000000001000a00000005081b0101010002000010000070210b0100011000000@8271271FEBB942D0990225A18A82E468",
            ["subBrand"] = "0",
            ["thirdPartyPkg"] = "com.huawei.browser",
            ["translateFlag"] = "0",
            ["ts"] = "1773313453715",
            ["uriParams"] = uriParams,
            ["ver"] = "1.1"
        };

        progress?.Report("正在发送请求...");

        using var content = new FormUrlEncodedContent(formData);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/x-www-form-urlencoded");

        var response = await _httpClient.PostAsync(url, content, ct);
        response.EnsureSuccessStatusCode();

        progress?.Report("正在解析响应...");

        // 手动处理 gzip 解压，避免 HttpClient 自动解压失败
        string json;
        var responseBytes = await response.Content.ReadAsByteArrayAsync(ct);

        var contentEncoding = response.Content.Headers.ContentEncoding;
        bool isGzip = contentEncoding.Contains("gzip");

        // 也检查魔数（1f 8b = gzip magic bytes）
        if (!isGzip && responseBytes.Length >= 2 && responseBytes[0] == 0x1f && responseBytes[1] == 0x8b)
            isGzip = true;

        if (isGzip)
        {
            using var compressed = new MemoryStream(responseBytes);
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip, Encoding.UTF8);
            json = await reader.ReadToEndAsync(ct);
        }
        else
        {
            json = Encoding.UTF8.GetString(responseBytes);
        }

        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("服务器返回了空响应，请检查网络连接或稍后重试。");

        JObject root;
        try
        {
            root = JObject.Parse(json);
        }
        catch (JsonReaderException ex)
        {
            // 截取前 200 字符帮助调试
            var preview = json.Length > 200 ? json[..200] : json;
            throw new InvalidOperationException($"响应解析失败（非 JSON 格式）。\n响应预览：{preview}", ex);
        }

        // 检查 API 错误码
        var rtnCode = root["rtnCode"]?.ToString();
        if (!string.IsNullOrEmpty(rtnCode) && rtnCode != "0" && rtnCode != "00")
        {
            var rtnMsg = root["rtnMsg"]?.ToString() ?? "未知错误";
            throw new InvalidOperationException($"API 返回错误 [{rtnCode}]：{rtnMsg}");
        }

        return ParseAppInfo(appId, root);
    }

    private static AppInfo ParseAppInfo(string appId, JObject root)
    {
        var info = new AppInfo { AppId = appId };

        var layoutDataList = root["layoutData"] as JArray ?? new JArray();

        foreach (var layout in layoutDataList)
        {
            var dataList = layout["dataList"] as JArray ?? new JArray();
            foreach (var item in dataList)
            {
                // 应用名称（排除非应用名的字段）
                if (item["name"] != null)
                {
                    var nameVal = item["name"]!.ToString();
                    if (!string.IsNullOrEmpty(nameVal) &&
                        nameVal != "应用介绍" &&
                        nameVal != "详情页标签胶囊词" &&
                        nameVal != "应用详情截图V4" &&
                        nameVal != "一句话介绍")
                    {
                        info.Name = nameVal;
                    }
                }

                if (item["package"] != null) info.Package = item["package"]!.ToString();
                if (item["versionName"] != null) info.VersionName = item["versionName"]!.ToString();
                if (item["versionCode"] != null) info.VersionCode = item["versionCode"]!.ToString();
                if (item["developer"] != null) info.Developer = item["developer"]!.ToString();
                if (item["sizeDesc"] != null) info.SizeDesc = item["sizeDesc"]!.ToString();
                if (item["downurl"] != null) info.DownloadUrl = item["downurl"]!.ToString();
                if (item["score"] != null) info.Score = item["score"]!.ToString();
                if (item["commentCount"] != null) info.CommentCount = item["commentCount"]!.ToString();
                if (item["appIntro"] != null) info.AppIntro = item["appIntro"]!.ToString();
                if (item["minAge"] != null) info.MinAge = item["minAge"]!.ToString();
                if (item["sha256"] != null) info.Sha256 = item["sha256"]!.ToString();
                if (item["md5"] != null) info.Md5 = item["md5"]!.ToString();
                if (item["icon"] != null) info.IconUrl = item["icon"]!.ToString();
                if (item["updateTime"] != null) info.UpdateTime = item["updateTime"]!.ToString();
                if (item["category"] != null) info.Category = item["category"]!.ToString();
            }
        }

        return info;
    }
}
