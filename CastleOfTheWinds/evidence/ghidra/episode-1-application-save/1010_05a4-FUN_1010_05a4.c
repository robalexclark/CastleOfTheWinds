// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:05a4; signature and types are provisional.
// Calls: [FUN_1010_1b7e]
// Callers: [FUN_10b0_01fe, FUN_1008_260c, FUN_1010_0522]

int __cdecl16far FUN_1010_05a4(int *param_1)

{
  uint uVar1;
  char *pcVar2;
  char *pcVar3;
  long lVar4;
  long lVar5;
  int local_12;
  int local_c;
  int local_8;
  
  uVar1 = (uint)*(byte *)((int)param_1 + 7);
  if (param_1[1] < 0) {
    param_1[1] = 0;
  }
  lVar4 = FUN_1010_1b7e();
  local_c = (int)lVar4;
  if (lVar4 < 0) {
LAB_1010_05ec:
    local_8 = -1;
  }
  else {
    if (((*(byte *)(param_1 + 3) & 8) == 0) && ((*(byte *)(param_1 + 0x50) & 1) == 0)) {
      return local_c - param_1[1];
    }
    local_8 = *param_1 - param_1[2];
    if ((*(byte *)(param_1 + 3) & 3) == 0) {
      if ((*(byte *)(param_1 + 3) & 0x80) == 0) {
        DAT_10f8_0896 = 0x16;
        goto LAB_1010_05ec;
      }
    }
    else if ((*(byte *)(uVar1 + 0x8ac) & 0x80) != 0) {
      for (pcVar3 = (char *)param_1[2]; pcVar3 < (char *)*param_1; pcVar3 = pcVar3 + 1) {
        if (*pcVar3 == '\n') {
          local_8 = local_8 + 1;
        }
      }
    }
    if (lVar4 != 0) {
      if ((*(byte *)(param_1 + 3) & 1) != 0) {
        if (param_1[1] == 0) {
          local_8 = 0;
        }
        else {
          local_12 = (*param_1 - param_1[2]) + param_1[1];
          if ((*(byte *)(uVar1 + 0x8ac) & 0x80) != 0) {
            lVar5 = FUN_1010_1b7e();
            if (lVar5 == lVar4) {
              pcVar2 = (char *)(local_12 + param_1[2]);
              for (pcVar3 = (char *)param_1[2]; pcVar3 < pcVar2; pcVar3 = pcVar3 + 1) {
                if (*pcVar3 == '\n') {
                  local_12 = local_12 + 1;
                }
              }
              if ((*(byte *)(param_1 + 0x50) & 0x20) != 0) {
                local_12 = local_12 + 1;
              }
            }
            else {
              FUN_1010_1b7e();
              local_12 = param_1[0x51];
              if ((*(byte *)(uVar1 + 0x8ac) & 4) != 0) {
                local_12 = local_12 + 1;
              }
            }
          }
          local_c = local_c - local_12;
        }
      }
      local_8 = local_c + local_8;
    }
  }
  return local_8;
}


